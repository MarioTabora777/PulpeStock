using System.Globalization;
using PulpeStock.Web.Models;

namespace PulpeStock.Web.Reportes;

public static class ReportesCsv
{
    public static byte[] Inventario(IEnumerable<FilaProducto> productos)
    {
        var filas = productos.Select(producto => new string?[]
        {
            producto.Nombre, producto.Marca, producto.Presentacion,
            producto.UltimoTotal?.ToString(CultureInfo.InvariantCulture),
            producto.UltimaFechaUtc.HasValue ? FechaConteo.EnHoraLocal(producto.UltimaFechaUtc.Value) : null,
            producto.UltimoTotal.HasValue ? "Contado" : "Sin conteo"
        });

        return ArchivoCsv.Crear(
            ["Producto", "Marca", "Presentación", "Último conteo", "Fecha del conteo (Honduras)", "Estado"], filas);
    }

    public static byte[] Historial(IEnumerable<FilaHistorial> conteos)
    {
        var filas = conteos.Select(conteo => new string?[]
        {
            FechaConteo.EnHoraLocal(conteo.FechaUtc), conteo.Nombre, conteo.Marca, conteo.Presentacion,
            conteo.TotalUnidades.ToString(CultureInfo.InvariantCulture)
        });

        return ArchivoCsv.Crear(
            ["Fecha del conteo (Honduras)", "Producto", "Marca", "Presentación", "Cantidad contada"], filas);
    }

    public static byte[] Reposicion(ListaReposicion reposicion)
    {
        var filas = reposicion.PorReponer.Concat(reposicion.PendientesDeConteo)
            .Select(producto => new string?[]
            {
                producto.Nombre, producto.Marca, producto.Presentacion,
                producto.UltimoTotal?.ToString(CultureInfo.InvariantCulture),
                producto.Minimo.ToString(CultureInfo.InvariantCulture),
                producto.UltimaFechaUtc.HasValue ? FechaConteo.EnHoraLocal(producto.UltimaFechaUtc.Value) : null,
                producto.UltimoTotal.HasValue ? "Por reponer" : "Pendiente de contar"
            });

        return ArchivoCsv.Crear(
            ["Producto", "Marca", "Presentación", "Último conteo", "Mínimo", "Fecha del conteo (Honduras)", "Estado"], filas);
    }
}
