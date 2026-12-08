using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using PulpeStock.Web.Datos;
using PulpeStock.Web.Inventario;

namespace PulpeStock.Tests;

public sealed class EsquemaSqliteTests
{
    [Fact]
    public async Task ExportaLasTablasConSusFilasClavesForaneasEIndicesReales()
    {
        await using var conexion = new SqliteConnection("Data Source=:memory:;Foreign Keys=True");
        await conexion.OpenAsync();
        await using var db = new InventarioDbContext(new DbContextOptionsBuilder<InventarioDbContext>().UseSqlite(conexion).Options);
        await db.Database.MigrateAsync();
        var producto = new Producto("Arroz", "Prueba", "Bolsa", null);
        db.Productos.Add(producto);
        await db.SaveChangesAsync();
        db.Conteos.AddRange(new ConteoInventario(producto.Id, 1, [], DateTime.UnixEpoch),
            new ConteoInventario(producto.Id, 0, [], DateTime.UnixEpoch.AddDays(1)));
        await db.SaveChangesAsync();

        var esquema = await EsquemaSqlite.ExportarAsync(db, TimeProvider.System);

        Assert.Equal("sqlite", esquema.Motor);
        Assert.Equal(10, esquema.Tablas.Count);
        Assert.All(esquema.Tablas, tabla => Assert.Contains(tabla.Columnas, columna => columna.Pk));
        Assert.Equal(8, esquema.Tablas.Sum(tabla => tabla.Relaciones.Count));
        Assert.Equal(1, esquema.Tablas.Single(tabla => tabla.Nombre == "Productos").Filas);
        var conteos = esquema.Tablas.Single(tabla => tabla.Nombre == "Conteos");
        Assert.Equal(2, conteos.Filas);
        Assert.Contains(conteos.Relaciones, clave => clave.Columna == "ProductoId" && clave.Referencia == "Productos.Id");
        Assert.Contains(conteos.Indices, indice => indice == "IX_Conteos_ProductoId_FechaUtc_Id");
        Assert.DoesNotContain(esquema.Tablas, tabla => tabla.Nombre.StartsWith("sqlite_") || tabla.Nombre.StartsWith("__EF"));
        Assert.All(esquema.Tablas, tabla => Assert.Empty(tabla.PoliticasRls));
    }

    [Fact]
    public async Task ConservaLaClaveCompuestaYLaNulabilidadDelModelo()
    {
        await using var conexion = new SqliteConnection("Data Source=:memory:");
        await conexion.OpenAsync();
        await using var db = new InventarioDbContext(new DbContextOptionsBuilder<InventarioDbContext>().UseSqlite(conexion).Options);
        await db.Database.EnsureCreatedAsync();
        var esquema = await EsquemaSqlite.ExportarAsync(db, TimeProvider.System);
        var tokens = esquema.Tablas.Single(tabla => tabla.Nombre == "AspNetUserTokens");
        Assert.Equal(new[] { "UserId", "LoginProvider", "Name" }, tokens.Columnas.Where(columna => columna.Pk).Select(columna => columna.Nombre));
        Assert.All(tokens.Columnas.Where(columna => columna.Pk), columna => Assert.False(columna.Nulo));
        var productos = esquema.Tablas.Single(tabla => tabla.Nombre == "Productos");
        Assert.False(productos.Columnas.Single(columna => columna.Nombre == "Nombre").Nulo);
        Assert.True(productos.Columnas.Single(columna => columna.Nombre == "CodigoBarras").Nulo);
    }

    [Fact]
    public async Task SerializaElFormatoSolicitadoSinExportarNombresCorreosNiHashes()
    {
        await using var conexion = new SqliteConnection("Data Source=:memory:");
        await conexion.OpenAsync();
        await using var db = new InventarioDbContext(new DbContextOptionsBuilder<InventarioDbContext>().UseSqlite(conexion).Options);
        await db.Database.EnsureCreatedAsync();
        var valorPrivado = Guid.NewGuid().ToString("N");
        db.Users.Add(new IdentityUser { UserName = valorPrivado, Email = valorPrivado + "@example.test", PasswordHash = valorPrivado });
        await db.SaveChangesAsync();
        var inicio = DateTime.UtcNow;
        var exportacion = await EsquemaSqlite.ExportarAsync(db, TimeProvider.System);
        var contenido = Encoding.UTF8.GetString(EsquemaSqlite.Serializar(exportacion));
        using var json = JsonDocument.Parse(contenido);
        Assert.InRange(json.RootElement.GetProperty("generado_at").GetDateTime(), inicio, DateTime.UtcNow);
        Assert.DoesNotContain(valorPrivado, contenido);
        var tabla = json.RootElement.GetProperty("tablas")[0];
        foreach (var campo in new[] { "nombre", "filas", "columnas", "indices", "relaciones", "politicas_rls" })
        {
            Assert.True(tabla.TryGetProperty(campo, out _));
        }
        Assert.Equal(System.Data.ConnectionState.Open, conexion.State);
        Assert.Equal(1, await db.Users.CountAsync());
    }

    [Fact]
    public async Task EscapaLosIdentificadoresDelEsquemaAlContarSusFilas()
    {
        await using var conexion = new SqliteConnection("Data Source=:memory:");
        await conexion.OpenAsync();
        await using var db = new InventarioDbContext(new DbContextOptionsBuilder<InventarioDbContext>().UseSqlite(conexion).Options);
        await db.Database.ExecuteSqlRawAsync("CREATE TABLE \"Tabla \"\"especial\"\"\" (Id INTEGER PRIMARY KEY, Nombre TEXT); INSERT INTO \"Tabla \"\"especial\"\"\" VALUES (1, 'dato');");
        var esquema = await EsquemaSqlite.ExportarAsync(db, TimeProvider.System);
        var tabla = Assert.Single(esquema.Tablas);
        Assert.Equal("Tabla \"especial\"", tabla.Nombre);
        Assert.Equal(1, tabla.Filas);
    }

    [Fact]
    public async Task TrataLasInstruccionesSqlEnUnNombreDeTablaComoParteDelIdentificador()
    {
        await using var conexion = new SqliteConnection("Data Source=:memory:");
        await conexion.OpenAsync();
        await using var db = new InventarioDbContext(new DbContextOptionsBuilder<InventarioDbContext>().UseSqlite(conexion).Options);
        await db.Database.ExecuteSqlRawAsync("""
            CREATE TABLE Protegida (Id INTEGER PRIMARY KEY);
            INSERT INTO Protegida VALUES (1);
            CREATE TABLE "Intento""; DROP TABLE Protegida; --" (Id INTEGER PRIMARY KEY);
            INSERT INTO "Intento""; DROP TABLE Protegida; --" VALUES (2);
            """);

        var esquema = await EsquemaSqlite.ExportarAsync(db, TimeProvider.System);

        Assert.Equal(2, esquema.Tablas.Count);
        Assert.Equal(1, esquema.Tablas.Single(tabla => tabla.Nombre == "Intento\"; DROP TABLE Protegida; --").Filas);
        await using var consulta = conexion.CreateCommand();
        consulta.CommandText = "SELECT COUNT(*) FROM Protegida";
        Assert.Equal(1, Convert.ToInt64(await consulta.ExecuteScalarAsync()));
    }
}
