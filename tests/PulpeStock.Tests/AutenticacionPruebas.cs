using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace PulpeStock.Tests;

internal static class ServiciosPruebas
{
    public static void AgregarUsuarioDePruebas(this IServiceCollection servicios) =>
        servicios.AddAuthentication(opciones =>
        {
            opciones.DefaultAuthenticateScheme = "Pruebas";
            opciones.DefaultChallengeScheme = "Pruebas";
        }).AddScheme<AuthenticationSchemeOptions, AutenticacionPruebas>("Pruebas", _ => { });
}

internal sealed class AutenticacionPruebas(
    IOptionsMonitor<AuthenticationSchemeOptions> opciones, ILoggerFactory logger, UrlEncoder encoder)
    : AuthenticationHandler<AuthenticationSchemeOptions>(opciones, logger, encoder)
{
    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var identidad = new ClaimsIdentity([
            new Claim(ClaimTypes.NameIdentifier, "usuario-de-pruebas"),
            new Claim(ClaimTypes.Name, "Encargada de pruebas"),
            new Claim(ClaimTypes.Role, "Encargada")
        ], Scheme.Name);
        return Task.FromResult(AuthenticateResult.Success(
            new AuthenticationTicket(new ClaimsPrincipal(identidad), Scheme.Name)));
    }
}
