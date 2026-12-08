using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using PulpeStock.Web.Models;

namespace PulpeStock.Web.Controllers;

[AllowAnonymous]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
[Route("")]
public sealed class AccesoController(SignInManager<IdentityUser> acceso) : Controller
{
    [HttpGet("login")]
    public IActionResult Login() => User.Identity?.IsAuthenticated == true
        ? Redirect("/admin") : View(new InicioSesion());

    [HttpPost("login")]
    [ValidateAntiForgeryToken]
    [EnableRateLimiting("acceso")]
    public async Task<IActionResult> Login(InicioSesion entrada, string? returnUrl = null)
    {
        if (!ModelState.IsValid)
        {
            entrada.Clave = string.Empty;
            ModelState.Remove(nameof(entrada.Clave));
            return View(entrada);
        }

        var resultado = await acceso.PasswordSignInAsync(entrada.Correo.Trim(), entrada.Clave,
            isPersistent: false, lockoutOnFailure: true);
        if (resultado.Succeeded)
        {
            return Url.IsLocalUrl(returnUrl) ? LocalRedirect(returnUrl) : Redirect("/admin");
        }

        entrada.Clave = string.Empty;
        ModelState.Remove(nameof(entrada.Clave));
        ModelState.AddModelError(string.Empty, "No se pudo iniciar sesión. Revisá tus datos o intentá más tarde.");
        return View(entrada);
    }

    [HttpPost("salir")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Salir()
    {
        await acceso.SignOutAsync();
        return Redirect("/");
    }

    [HttpGet("acceso-denegado")]
    public IActionResult Denegado()
    {
        Response.StatusCode = StatusCodes.Status403Forbidden;
        return View();
    }
}
