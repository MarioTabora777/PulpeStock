using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PulpeStock.Web.Datos;
using PulpeStock.Web.Seguridad;

namespace PulpeStock.Web.Controllers;

[Authorize(Roles = ConfiguracionAcceso.RolEncargada)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class PortalController(InventarioDbContext db) : Controller
{
    [HttpGet("/admin")]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        ViewData["ProductosActivos"] = await db.Productos.CountAsync(producto => producto.Activo, cancellationToken);
        ViewData["Conteos"] = await db.Conteos.CountAsync(cancellationToken);
        return View();
    }
}
