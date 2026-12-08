using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using PulpeStock.Web.Datos;

if (args.Length != 2)
{
    Console.Error.WriteLine("Uso: dotnet run --project tools/PulpeStock.DbExport -- <archivo.db> <destino.json>");
    return 2;
}

var archivo = Path.GetFullPath(args[0]);
if (!File.Exists(archivo))
{
    Console.Error.WriteLine("La base indicada no existe. No se creará una base vacía para exportar.");
    return 2;
}

var conexion = new SqliteConnectionStringBuilder { DataSource = archivo, Mode = SqliteOpenMode.ReadOnly };
await using var db = new InventarioDbContext(new DbContextOptionsBuilder<InventarioDbContext>()
    .UseSqlite(conexion.ToString()).Options);
var esquema = await EsquemaSqlite.ExportarAsync(db, TimeProvider.System);
var destino = Path.GetFullPath(args[1]);
if (Path.GetFullPath(archivo).Equals(destino, StringComparison.OrdinalIgnoreCase))
{
    Console.Error.WriteLine("El destino JSON debe ser diferente del archivo de base de datos.");
    return 2;
}
Directory.CreateDirectory(Path.GetDirectoryName(destino)!);
await File.WriteAllBytesAsync(destino, EsquemaSqlite.Serializar(esquema));
var mayor = esquema.Tablas.OrderByDescending(tabla => tabla.Filas).ThenBy(tabla => tabla.Nombre, StringComparer.Ordinal).FirstOrDefault();
Console.WriteLine($"Tablas: {esquema.Tablas.Count}");
Console.WriteLine($"Relaciones: {esquema.Tablas.Sum(tabla => tabla.Relaciones.Count)}");
Console.WriteLine($"Tablas con filas: {esquema.Tablas.Count(tabla => tabla.Filas > 0)}");
Console.WriteLine($"Más filas: {mayor?.Nombre} ({mayor?.Filas ?? 0})");
return 0;
