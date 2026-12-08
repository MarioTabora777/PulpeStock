using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using PulpeStock.Web.Seguridad;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using PulpeStock.Web.Datos;
using PulpeStock.Web.Inventario;
using PulpeStock.Web.Models;

namespace PulpeStock.Web.Controllers;

[Authorize(Roles = ConfiguracionAcceso.RolEncargada)]
public sealed class ProductosController(InventarioDbContext db, TimeProvider reloj) : Controller
{
    public async Task<IActionResult> Index(
        [Bind(nameof(ListadoProductos.Estado))] ListadoProductos listado, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return View(listado);
        }

        var consulta = db.Productos.AsNoTracking();
        if (listado.Estado != EstadoProductos.Todos)
        {
            var activo = listado.Estado == EstadoProductos.Activos;
            consulta = consulta.Where(producto => producto.Activo == activo);
        }

        listado.Productos = await consulta
            .OrderBy(producto => producto.Nombre).ThenBy(producto => producto.Marca)
            .ThenBy(producto => producto.Presentacion)
            .ConUltimoConteo()
            .ToListAsync(cancellationToken);

        return View(listado);
    }

    [HttpGet]
    public IActionResult Nuevo() => View(new DatosProducto());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Nuevo(DatosProducto entrada, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return View(entrada);
        }

        var producto = new Producto(entrada.Nombre, entrada.Marca, entrada.Presentacion, entrada.CodigoBarras);
        db.Productos.Add(producto);

        if (!await GuardarProducto(cancellationToken))
        {
            return View(entrada);
        }

        return RedirectToAction(nameof(Detalle), new { id = producto.Id });
    }

    [HttpGet]
    public async Task<IActionResult> Editar(int id, CancellationToken cancellationToken)
    {
        var producto = await BuscarProducto(id, cancellationToken);
        if (producto is null)
        {
            return NotFound();
        }

        return View(new DatosProducto
        {
            Nombre = producto.Nombre,
            Marca = producto.Marca,
            Presentacion = producto.Presentacion,
            CodigoBarras = producto.CodigoBarras
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Editar(int id, DatosProducto entrada, CancellationToken cancellationToken)
    {
        var producto = await db.Productos.SingleOrDefaultAsync(producto => producto.Id == id, cancellationToken);
        if (producto is null)
        {
            return NotFound();
        }

        if (!ModelState.IsValid)
        {
            return View(entrada);
        }

        producto.ActualizarDatos(entrada.Nombre, entrada.Marca, entrada.Presentacion, entrada.CodigoBarras);
        if (!await GuardarProducto(cancellationToken))
        {
            return View(entrada);
        }

        return RedirectToAction(nameof(Detalle), new { id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public Task<IActionResult> Desactivar(int id, CancellationToken cancellationToken) =>
        CambiarEstado(id, false, cancellationToken);

    [HttpPost, ValidateAntiForgeryToken]
    public Task<IActionResult> Reactivar(int id, CancellationToken cancellationToken) =>
        CambiarEstado(id, true, cancellationToken);

    public async Task<IActionResult> Detalle(int id, CancellationToken cancellationToken)
    {
        var producto = await BuscarProducto(id, cancellationToken);
        if (producto is null)
        {
            return NotFound();
        }

        var conteos = await db.Conteos.AsNoTracking().Where(conteo => conteo.ProductoId == id)
            .OrderByDescending(conteo => conteo.FechaUtc).ThenByDescending(conteo => conteo.Id)
            .ToListAsync(cancellationToken);

        return View(new DetalleProducto(producto, conteos));
    }

    [HttpGet]
    public async Task<IActionResult> Contar(int id, CancellationToken cancellationToken)
    {
        var producto = await BuscarProducto(id, cancellationToken);
        if (producto is null)
        {
            return NotFound();
        }

        if (!producto.Activo)
        {
            return MostrarProductoInactivo(producto);
        }

        return View(new RegistroConteo { Producto = producto });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Contar(
        int id, [Bind(nameof(RegistroConteo.UnidadesSueltas), nameof(RegistroConteo.Paquetes))] RegistroConteo entrada,
        CancellationToken cancellationToken)
    {
        await using var transaccion = await db.Database.BeginTransactionAsync(cancellationToken);
        var producto = await BuscarProducto(id, cancellationToken);
        if (producto is null)
        {
            return NotFound();
        }

        if (!producto.Activo)
        {
            return MostrarProductoInactivo(producto);
        }

        entrada.Producto = producto;
        foreach (var error in entrada.ValidarPaquetes())
        {
            ModelState.TryAddModelError(error.Campo, error.Mensaje);
        }
        if (!ModelState.IsValid)
        {
            return View(entrada);
        }

        var paquetes = entrada.Paquetes
            .Where(paquete => paquete.Cantidad.HasValue && paquete.UnidadesPorPaquete.HasValue)
            .Select(paquete => new PaqueteContado(paquete.Cantidad!.Value, paquete.UnidadesPorPaquete!.Value))
            .ToArray();

        if (!entrada.UnidadesSueltas.HasValue && paquetes.Length == 0)
        {
            ModelState.AddModelError(string.Empty, "Ingresá un conteo. Si el producto se agotó, ingresá 0 unidades.");
            return View(entrada);
        }

        ConteoInventario conteo;
        try
        {
            conteo = new ConteoInventario(id, entrada.UnidadesSueltas ?? 0, paquetes, reloj.GetUtcNow().UtcDateTime);
        }
        catch (OverflowException)
        {
            ModelState.AddModelError(string.Empty, "El total supera la cantidad máxima permitida.");
            return View(entrada);
        }

        db.Conteos.Add(conteo);
        await db.SaveChangesAsync(cancellationToken);
        await transaccion.CommitAsync(cancellationToken);
        return RedirectToAction(nameof(Detalle), new { id });
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error() => View();

    private async Task<IActionResult> CambiarEstado(int id, bool activo, CancellationToken cancellationToken)
    {
        var producto = await db.Productos.SingleOrDefaultAsync(producto => producto.Id == id, cancellationToken);
        if (producto is null)
        {
            return NotFound();
        }

        producto.EstablecerEstado(activo);
        await db.SaveChangesAsync(cancellationToken);
        return RedirectToAction(nameof(Detalle), new { id });
    }

    private IActionResult MostrarProductoInactivo(Producto producto)
    {
        Response.StatusCode = StatusCodes.Status409Conflict;
        return View("Inactivo", producto);
    }

    private Task<Producto?> BuscarProducto(int id, CancellationToken cancellationToken) =>
        db.Productos.AsNoTracking().SingleOrDefaultAsync(producto => producto.Id == id, cancellationToken);

    private async Task<bool> GuardarProducto(CancellationToken cancellationToken)
    {
        try
        {
            await db.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException error) when (error.InnerException is SqliteException { SqliteExtendedErrorCode: 2067 })
        {
            ModelState.AddModelError(nameof(DatosProducto.CodigoBarras), "Ese código de barras ya está registrado.");
            return false;
        }
    }
}
