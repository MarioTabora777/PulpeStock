using System.Data;
using System.Text.Json;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace PulpeStock.Web.Datos;

public static class EsquemaSqlite
{
    private static readonly JsonSerializerOptions Formato = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        WriteIndented = true
    };

    public static async Task<ExportacionEsquema> ExportarAsync(
        InventarioDbContext db, TimeProvider reloj, CancellationToken cancellationToken = default)
    {
        var conexion = (SqliteConnection)db.Database.GetDbConnection();
        var abrir = conexion.State != ConnectionState.Open;
        if (abrir) await conexion.OpenAsync(cancellationToken);
        try
        {
            // Una transacción de lectura mantiene coherentes el esquema y los recuentos.
            await using var transaccion = conexion.BeginTransaction(deferred: true);
            var tablas = new List<TablaExportada>();
            var nombres = await LeerNombres(conexion, transaccion,
                """
                SELECT name FROM sqlite_schema
                WHERE type = 'table' AND name NOT LIKE 'sqlite_%'
                  AND name NOT IN ('__EFMigrationsHistory', '__EFMigrationsLock')
                ORDER BY name
                """, null, cancellationToken);
            foreach (var nombre in nombres)
            {
                var columnas = await LeerColumnas(conexion, transaccion, nombre, cancellationToken);
                var indices = await LeerNombres(conexion, transaccion,
                    "SELECT name FROM pragma_index_list($tabla) ORDER BY name", nombre, cancellationToken);
                var relaciones = await LeerRelaciones(conexion, transaccion, nombre, cancellationToken);
                await using var cantidad = conexion.CreateCommand();
                cantidad.Transaction = transaccion;
                cantidad.CommandText = $"SELECT COUNT(*) FROM {Citar(nombre)}";
                var filas = Convert.ToInt64(await cantidad.ExecuteScalarAsync(cancellationToken));
                tablas.Add(new TablaExportada(nombre, filas, columnas, indices, relaciones, []));
            }
            return new ExportacionEsquema(reloj.GetUtcNow().UtcDateTime, "sqlite", tablas);
        }
        finally
        {
            if (abrir) await conexion.CloseAsync();
        }
    }

    public static byte[] Serializar(ExportacionEsquema esquema) => JsonSerializer.SerializeToUtf8Bytes(esquema, Formato);

    private static async Task<List<string>> LeerNombres(SqliteConnection conexion, SqliteTransaction transaccion,
        string sql, string? tabla, CancellationToken cancellationToken)
    {
        await using var consulta = conexion.CreateCommand();
        consulta.Transaction = transaccion;
        consulta.CommandText = sql;
        if (tabla is not null) consulta.Parameters.AddWithValue("$tabla", tabla);
        var nombres = new List<string>();
        await using var lector = await consulta.ExecuteReaderAsync(cancellationToken);
        while (await lector.ReadAsync(cancellationToken)) nombres.Add(lector.GetString(0));
        return nombres;
    }

    private static async Task<List<ColumnaExportada>> LeerColumnas(SqliteConnection conexion,
        SqliteTransaction transaccion, string tabla, CancellationToken cancellationToken)
    {
        await using var consulta = conexion.CreateCommand();
        consulta.Transaction = transaccion;
        consulta.CommandText = "SELECT name, type, \"notnull\", pk FROM pragma_table_info($tabla) ORDER BY cid";
        consulta.Parameters.AddWithValue("$tabla", tabla);
        var columnas = new List<ColumnaExportada>();
        await using var lector = await consulta.ExecuteReaderAsync(cancellationToken);
        while (await lector.ReadAsync(cancellationToken))
        {
            var pk = lector.GetInt32(3) > 0;
            columnas.Add(new ColumnaExportada(lector.GetString(0), lector.GetString(1), pk,
                !pk && lector.GetInt32(2) == 0));
        }
        return columnas;
    }

    private static async Task<List<RelacionExportada>> LeerRelaciones(SqliteConnection conexion,
        SqliteTransaction transaccion, string tabla, CancellationToken cancellationToken)
    {
        await using var consulta = conexion.CreateCommand();
        consulta.Transaction = transaccion;
        consulta.CommandText = "SELECT id, \"table\", \"from\", \"to\" FROM pragma_foreign_key_list($tabla) ORDER BY id, seq";
        consulta.Parameters.AddWithValue("$tabla", tabla);
        var claves = new List<(int Id, string Tabla, string Columna, string Referida)>();
        await using var lector = await consulta.ExecuteReaderAsync(cancellationToken);
        while (await lector.ReadAsync(cancellationToken))
        {
            claves.Add((lector.GetInt32(0), lector.GetString(1), lector.GetString(2), lector.GetString(3)));
        }
        return claves.GroupBy(clave => clave.Id).Select(grupo => new RelacionExportada(
            string.Join(",", grupo.Select(clave => clave.Columna)),
            grupo.First().Tabla + "." + string.Join(",", grupo.Select(clave => clave.Referida)))).ToList();
    }

    private static string Citar(string identificador) => "\"" + identificador.Replace("\"", "\"\"") + "\"";
}

public sealed record ExportacionEsquema(DateTime GeneradoAt, string Motor, IReadOnlyList<TablaExportada> Tablas);
public sealed record TablaExportada(string Nombre, long Filas, IReadOnlyList<ColumnaExportada> Columnas,
    IReadOnlyList<string> Indices, IReadOnlyList<RelacionExportada> Relaciones, IReadOnlyList<string> PoliticasRls);
public sealed record ColumnaExportada(string Nombre, string Tipo, bool Pk, bool Nulo);
public sealed record RelacionExportada(string Columna, string Referencia);
