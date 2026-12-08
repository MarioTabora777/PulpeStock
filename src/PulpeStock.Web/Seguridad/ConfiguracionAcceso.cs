using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Identity;
using PulpeStock.Web.Datos;

namespace PulpeStock.Web.Seguridad;

public static class ConfiguracionAcceso
{
    public const string RolEncargada = "Encargada";

    public static IServiceCollection AgregarAcceso(this IServiceCollection servicios, IWebHostEnvironment entorno)
    {
        servicios.AddIdentity<IdentityUser, IdentityRole>(opciones =>
        {
            opciones.User.RequireUniqueEmail = true;
            opciones.Password.RequiredLength = 12;
            opciones.Lockout.MaxFailedAccessAttempts = 5;
            opciones.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
        }).AddEntityFrameworkStores<InventarioDbContext>().AddDefaultTokenProviders();

        servicios.ConfigureApplicationCookie(opciones =>
        {
            opciones.LoginPath = "/login";
            opciones.AccessDeniedPath = "/acceso-denegado";
            opciones.Cookie.Name = "PulpeStock.Sesion";
            opciones.Cookie.HttpOnly = true;
            opciones.Cookie.SameSite = SameSiteMode.Lax;
            opciones.Cookie.SecurePolicy = entorno.IsDevelopment()
                ? CookieSecurePolicy.SameAsRequest : CookieSecurePolicy.Always;
            opciones.ExpireTimeSpan = TimeSpan.FromMinutes(30);
            opciones.SlidingExpiration = true;
        });

        servicios.AddRateLimiter(opciones =>
        {
            opciones.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            opciones.AddPolicy("acceso", contexto => RateLimitPartition.GetFixedWindowLimiter(
                contexto.Connection.RemoteIpAddress?.ToString() ?? "conexion-local",
                _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = 10,
                    Window = TimeSpan.FromMinutes(1),
                    QueueLimit = 0
                }));
            opciones.OnRejected = async (contexto, token) =>
            {
                contexto.HttpContext.Response.Headers.RetryAfter = "60";
                await contexto.HttpContext.Response.WriteAsync("Demasiados intentos. Volvé a intentarlo en un minuto.", token);
            };
        });
        return servicios;
    }

    public static async Task PrepararUsuarioInicialAsync(this IServiceProvider servicios, IConfiguration configuracion)
    {
        var correo = configuracion["Acceso:CorreoInicial"]?.Trim();
        var clave = configuracion["Acceso:ClaveInicial"];
        if (string.IsNullOrWhiteSpace(correo) && string.IsNullOrEmpty(clave))
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(correo) || string.IsNullOrEmpty(clave))
        {
            throw new InvalidOperationException("Configurá Acceso__CorreoInicial y Acceso__ClaveInicial para crear el acceso inicial.");
        }

        var usuarios = servicios.GetRequiredService<UserManager<IdentityUser>>();
        if (await usuarios.FindByEmailAsync(correo) is not null)
        {
            return;
        }

        var roles = servicios.GetRequiredService<RoleManager<IdentityRole>>();
        if (!await roles.RoleExistsAsync(RolEncargada))
        {
            Comprobar(await roles.CreateAsync(new IdentityRole(RolEncargada)));
        }

        var usuario = new IdentityUser { UserName = correo, Email = correo };
        Comprobar(await usuarios.CreateAsync(usuario, clave));
        Comprobar(await usuarios.AddToRoleAsync(usuario, RolEncargada));
    }

    private static void Comprobar(IdentityResult resultado)
    {
        if (!resultado.Succeeded)
        {
            throw new InvalidOperationException("No se pudo configurar el acceso inicial: "
                + string.Join("; ", resultado.Errors.Select(error => error.Code)));
        }
    }
}
