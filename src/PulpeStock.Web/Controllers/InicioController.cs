using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PulpeStock.Web.Datos;

namespace PulpeStock.Web.Controllers;

[AllowAnonymous]
[Route("")]
public sealed class InicioController : Controller
{
    [HttpGet("")]
    public IActionResult Index() => View();

    [Route("error/{codigo:int}")]
    public IActionResult Estado(int codigo)
    {
        Response.StatusCode = codigo is >= 400 and <= 599 ? codigo : 404;
        ViewData["Codigo"] = Response.StatusCode;
        return View();
    }

    [HttpGet("api/health")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Health([FromServices] InventarioDbContext db, CancellationToken cancellationToken)
    {
        var disponible = await db.Database.CanConnectAsync(cancellationToken);
        return StatusCode(disponible ? 200 : 503, new
        {
            status = disponible ? "ok" : "unavailable",
            servicio = "PulpeStock",
            timestampUtc = DateTimeOffset.UtcNow
        });
    }
}
