using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PulpeStock.Web.Datos;
using PulpeStock.Web.Seguridad;

namespace PulpeStock.Web.Controllers;

[Authorize(Roles = ConfiguracionAcceso.RolEncargada)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
[Route("admin")]
public sealed class PortalController(InventarioDbContext db, TimeProvider reloj) : Controller
{
    [HttpGet("")]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        ViewData["ProductosActivos"] = await db.Productos.CountAsync(producto => producto.Activo, cancellationToken);
        ViewData["Conteos"] = await db.Conteos.CountAsync(cancellationToken);
        return View();
    }

    [HttpGet("exportar-esquema")]
    public async Task<IActionResult> ExportarEsquema(CancellationToken cancellationToken)
    {
        var esquema = await EsquemaSqlite.ExportarAsync(db, reloj, cancellationToken);
        return File(EsquemaSqlite.Serializar(esquema), "application/json; charset=utf-8", "db-export.json");
    }
}
