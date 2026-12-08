using Microsoft.AspNetCore.Authorization;

namespace PulpeStock.Web.Seguridad;

public sealed class CabecerasSeguridad(RequestDelegate siguiente, IWebHostEnvironment entorno)
{
    public async Task InvokeAsync(HttpContext contexto)
    {
        contexto.Response.OnStarting(() =>
        {
            var cabeceras = contexto.Response.Headers;
            cabeceras["X-Content-Type-Options"] = "nosniff";
            cabeceras["X-Frame-Options"] = "DENY";
            cabeceras["Referrer-Policy"] = "strict-origin-when-cross-origin";
            cabeceras["Permissions-Policy"] = "camera=(), microphone=(), geolocation=()";
            cabeceras["Content-Security-Policy"] = "default-src 'self'; script-src 'self'; style-src 'self'; "
                + "img-src 'self' data:; font-src 'self'; connect-src 'self'; object-src 'none'; "
                + "base-uri 'self'; form-action 'self'; frame-ancestors 'none'";
            if (!entorno.IsDevelopment())
            {
                cabeceras["Strict-Transport-Security"] = "max-age=31536000";
            }
            var privada = contexto.GetEndpoint()?.Metadata.GetOrderedMetadata<IAuthorizeData>().Count > 0;
            if (privada || contexto.User.Identity?.IsAuthenticated == true || contexto.Request.Path == "/login")
            {
                cabeceras.CacheControl = "no-store, no-cache, private";
                cabeceras.Pragma = "no-cache";
                cabeceras["X-Robots-Tag"] = "noindex, nofollow, noarchive";
            }
            return Task.CompletedTask;
        });
        await siguiente(contexto);
    }
}
