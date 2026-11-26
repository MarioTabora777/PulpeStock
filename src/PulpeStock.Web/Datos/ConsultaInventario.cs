using PulpeStock.Web.Inventario;
using PulpeStock.Web.Models;

namespace PulpeStock.Web.Datos;

public static class ConsultaInventario
{
    public static IQueryable<FilaProducto> ConUltimoConteo(this IQueryable<Producto> productos) =>
        productos.Select(producto => new FilaProducto(
            producto.Id, producto.Nombre, producto.Marca, producto.Presentacion,
            producto.Conteos.OrderByDescending(conteo => conteo.FechaUtc).ThenByDescending(conteo => conteo.Id)
                .Select(conteo => (int?)conteo.TotalUnidades).FirstOrDefault(),
            producto.Conteos.OrderByDescending(conteo => conteo.FechaUtc).ThenByDescending(conteo => conteo.Id)
                .Select(conteo => (DateTime?)conteo.FechaUtc).FirstOrDefault(), producto.Activo));
}
