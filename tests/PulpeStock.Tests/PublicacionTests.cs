using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using PulpeStock.Web.Datos;
using PulpeStock.Web.Inventario;

namespace PulpeStock.Tests;

public sealed class PublicacionTests
{
    [Fact]
    public async Task LaPortadaPublicaNoExponeProductosNiConteos()
    {
        using var app = new AplicacionPublica();
        using var cliente = app.CrearCliente();
        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<InventarioDbContext>();
        db.Productos.Add(new Producto("Producto privado de prueba", "Marca privada", "Bolsa", null));
        await db.SaveChangesAsync();
        var portada = await cliente.GetStringAsync("/");
        Assert.Contains("Iniciar sesión", portada);
        Assert.DoesNotContain("Producto privado de prueba", portada);
        Assert.Contains("LEARN-CAP-33FEE1B7", portada);
        Assert.Contains("property=\"og:image\"", portada);
    }

    [Theory]
    [InlineData("/admin")]
    [InlineData("/admin/exportar-esquema")]
    [InlineData("/Productos")]
    [InlineData("/Productos/Nuevo")]
    [InlineData("/Reposicion")]
    [InlineData("/Reportes?descargar=true")]
    [InlineData("/Reportes/Historial?descargar=true")]
    public async Task ExigeSesionAntesDeEntregarDatosPrivados(string ruta)
    {
        using var app = new AplicacionPublica();
        using var cliente = app.CrearCliente();
        using var respuesta = await cliente.GetAsync(ruta);
        Assert.Equal(HttpStatusCode.Redirect, respuesta.StatusCode);
        Assert.StartsWith("https://localhost/login", respuesta.Headers.Location?.ToString());
        Assert.True(respuesta.Headers.CacheControl?.NoStore);
        Assert.DoesNotContain("Producto privado", await respuesta.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task IniciaSesionConIdentityYLaCierraSinConservarAcceso()
    {
        using var app = new AplicacionPublica();
        using var cliente = app.CrearCliente();
        using var respuesta = await Entrar(cliente, app.ClaveInicial);
        Assert.Equal(HttpStatusCode.Redirect, respuesta.StatusCode);
        Assert.Equal("/admin", respuesta.Headers.Location?.ToString());
        var cookie = Assert.Single(respuesta.Headers.GetValues("Set-Cookie"), valor => valor.StartsWith("PulpeStock.Sesion="));
        Assert.Contains("httponly", cookie.ToLowerInvariant());
        Assert.Contains("secure", cookie.ToLowerInvariant());
        Assert.Contains("samesite=lax", cookie.ToLowerInvariant());
        var panel = await cliente.GetStringAsync("/admin");
        Assert.Contains("Productos activos", panel);
        var token = ExtraerToken(panel);
        using var salida = await cliente.PostAsync("/salir", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token
        }));
        Assert.Equal(HttpStatusCode.Redirect, salida.StatusCode);
        using var privado = await cliente.GetAsync("/admin");
        Assert.StartsWith("https://localhost/login", privado.Headers.Location?.ToString());
    }

    [Fact]
    public async Task ElEnlaceProductosDelMenuAbreElCatalogo()
    {
        using var app = new AplicacionPublica();
        using var cliente = app.CrearCliente();
        using var login = await Entrar(cliente, app.ClaveInicial);
        Assert.Equal(HttpStatusCode.Redirect, login.StatusCode);

        var panel = await cliente.GetStringAsync("/admin");
        var enlace = Regex.Match(panel, "<a href=\"([^\"]+)\">Productos</a>");
        Assert.True(enlace.Success);
        var destino = enlace.Groups[1].Value;
        Assert.Equal("/Productos", destino);
        Assert.Contains("Nuevo producto", await cliente.GetStringAsync(destino));
    }

    [Fact]
    public async Task NoAceptaUnaClaveIncorrectaNiLaDevuelveEnElHtml()
    {
        using var app = new AplicacionPublica();
        using var cliente = app.CrearCliente();
        var incorrecta = Guid.NewGuid().ToString("N");
        using var respuesta = await Entrar(cliente, incorrecta);
        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        var html = await respuesta.Content.ReadAsStringAsync();
        Assert.Contains("No se pudo iniciar", WebUtility.HtmlDecode(html));
        Assert.DoesNotContain(incorrecta, html);
        using var privado = await cliente.GetAsync("/admin");
        Assert.Equal(HttpStatusCode.Redirect, privado.StatusCode);
    }

    [Fact]
    public async Task CincoIntentosFallidosBloqueanLaCuentaAunqueLaClavePosteriorSeaCorrecta()
    {
        using var app = new AplicacionPublica();
        using var cliente = app.CrearCliente();
        for (var intento = 0; intento < 5; intento++)
        {
            using var fallo = await Entrar(cliente, Guid.NewGuid().ToString("N"));
        }
        using var respuesta = await Entrar(cliente, app.ClaveInicial);
        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        Assert.Contains("No se pudo iniciar", WebUtility.HtmlDecode(await respuesta.Content.ReadAsStringAsync()));
    }

    [Fact]
    public async Task RechazaLoginSinTokenYNoPermiteRedirigirFueraDelSitio()
    {
        using var app = new AplicacionPublica();
        using var cliente = app.CrearCliente();
        using var sinToken = await cliente.PostAsync("/login", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Correo"] = AplicacionPublica.Correo, ["Clave"] = app.ClaveInicial
        }));
        Assert.Equal(HttpStatusCode.BadRequest, sinToken.StatusCode);
        using var redireccion = await Entrar(cliente, app.ClaveInicial, "https://example.org/");
        Assert.Equal("/admin", redireccion.Headers.Location?.ToString());
    }

    [Fact]
    public async Task GuardaUnHashDeLaClaveYNoSuTextoOriginal()
    {
        using var app = new AplicacionPublica();
        await using var scope = app.Services.CreateAsyncScope();
        var usuarios = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();
        var usuario = await usuarios.FindByEmailAsync(AplicacionPublica.Correo);
        Assert.NotNull(usuario);
        Assert.NotEqual(app.ClaveInicial, usuario.PasswordHash);
        Assert.True(await usuarios.CheckPasswordAsync(usuario, app.ClaveInicial));
        Assert.True(await usuarios.IsInRoleAsync(usuario, "Encargada"));
    }

    [Fact]
    public async Task UnaCuentaSinElRolEncargadaNoPuedeConsultarElInventario()
    {
        using var app = new AplicacionPublica();
        using var cliente = app.CrearCliente();
        await using (var scope = app.Services.CreateAsyncScope())
        {
            var usuarios = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();
            var usuario = (await usuarios.FindByEmailAsync(AplicacionPublica.Correo))!;
            Assert.True((await usuarios.RemoveFromRoleAsync(usuario, "Encargada")).Succeeded);
        }
        using var login = await Entrar(cliente, app.ClaveInicial);
        using var privado = await cliente.GetAsync("/admin");
        Assert.EndsWith("/acceso-denegado?ReturnUrl=%2Fadmin", privado.Headers.Location?.ToString());
    }

    [Fact]
    public async Task HealthcheckEsPublicoYDevuelveJsonConConexionComprobada()
    {
        using var app = new AplicacionPublica();
        using var cliente = app.CrearCliente();
        using var respuesta = await cliente.GetAsync("/api/health");
        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        Assert.Equal("application/json", respuesta.Content.Headers.ContentType?.MediaType);
        using var json = JsonDocument.Parse(await respuesta.Content.ReadAsStringAsync());
        Assert.Equal("ok", json.RootElement.GetProperty("status").GetString());
        Assert.Equal("PulpeStock", json.RootElement.GetProperty("servicio").GetString());
    }

    [Fact]
    public async Task LaPaginaInexistenteConserva404YExplicaComoContinuar()
    {
        using var app = new AplicacionPublica();
        using var cliente = app.CrearCliente();
        using var respuesta = await cliente.GetAsync("/esta-pagina-no-existe");
        Assert.Equal(HttpStatusCode.NotFound, respuesta.StatusCode);
        Assert.Contains("Volver al inicio", await respuesta.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task EntregaCabecerasDeSeguridadEnProduccion()
    {
        using var app = new AplicacionPublica();
        using var cliente = app.CrearCliente();
        using var respuesta = await cliente.GetAsync("/");
        Assert.Equal("nosniff", Assert.Single(respuesta.Headers.GetValues("X-Content-Type-Options")));
        Assert.Equal("DENY", Assert.Single(respuesta.Headers.GetValues("X-Frame-Options")));
        Assert.Contains("frame-ancestors 'none'", Assert.Single(respuesta.Headers.GetValues("Content-Security-Policy")));
        Assert.Contains("max-age=", Assert.Single(respuesta.Headers.GetValues("Strict-Transport-Security")));
    }

    [Fact]
    public async Task AutorizaSoloElCssDeLaPresentacionSinRelajarLasDemasPaginas()
    {
        using var app = new AplicacionPublica();
        using var cliente = app.CrearCliente();
        using var respuesta = await cliente.GetAsync("/presentacion.html");
        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        Assert.Equal("text/html", respuesta.Content.Headers.ContentType?.MediaType);
        var html = (await respuesta.Content.ReadAsStringAsync()).Replace("\r\n", "\n").Replace('\r', '\n');
        var estilos = Assert.Single(Regex.Matches(html, "<style>(.*?)</style>", RegexOptions.Singleline).Cast<Match>());
        var hash = Convert.ToBase64String(SHA256.HashData(Encoding.UTF8.GetBytes(estilos.Groups[1].Value)));
        var politica = Assert.Single(respuesta.Headers.GetValues("Content-Security-Policy"));
        Assert.Contains($"style-src 'self' 'sha256-{hash}';", politica);
        Assert.Contains("script-src 'self';", politica);
        Assert.Contains("frame-ancestors 'none'", politica);
        Assert.DoesNotContain("'unsafe-inline'", politica);
        using var portada = await cliente.GetAsync("/");
        var politicaPortada = Assert.Single(portada.Headers.GetValues("Content-Security-Policy"));
        Assert.Contains("style-src 'self';", politicaPortada);
        Assert.DoesNotContain("'sha256-", politicaPortada);
        Assert.Contains("/presentacion.html", await portada.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task PublicaManifestIconosWorkerYVerificacionSinExponerDatos()
    {
        using var app = new AplicacionPublica();
        using var cliente = app.CrearCliente();
        using var json = JsonDocument.Parse(await cliente.GetStringAsync("/manifest.json"));
        Assert.Equal("standalone", json.RootElement.GetProperty("display").GetString());
        foreach (var icono in json.RootElement.GetProperty("icons").EnumerateArray())
        {
            using var respuesta = await cliente.GetAsync(icono.GetProperty("src").GetString());
            Assert.Equal("image/png", respuesta.Content.Headers.ContentType?.MediaType);
            Assert.True((await respuesta.Content.ReadAsByteArrayAsync()).Length > 100);
        }
        Assert.Contains("LEARN-CAP-33FEE1B7", await cliente.GetStringAsync("/verificacion.txt"));
        Assert.Contains("Disallow: /admin", await cliente.GetStringAsync("/robots.txt"));
        Assert.Contains("ARCHIVOS_PUBLICOS.includes", await cliente.GetStringAsync("/service-worker.js"));
    }

    [Fact]
    public async Task LaEncargadaDescargaElEsquemaConRecuentosDeSuInstalacion()
    {
        using var app = new AplicacionPublica();
        using var cliente = app.CrearCliente();
        using var login = await Entrar(cliente, app.ClaveInicial);
        using var respuesta = await cliente.GetAsync("/admin/exportar-esquema");
        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        Assert.Equal("application/json", respuesta.Content.Headers.ContentType?.MediaType);
        Assert.Equal("db-export.json", respuesta.Content.Headers.ContentDisposition?.FileName?.Trim('"'));
        Assert.True(respuesta.Headers.CacheControl?.NoStore);
        var contenido = await respuesta.Content.ReadAsStringAsync();
        Assert.DoesNotContain(app.ClaveInicial, contenido);
        Assert.DoesNotContain(AplicacionPublica.Correo, contenido);
        using var json = JsonDocument.Parse(contenido);
        var tablas = json.RootElement.GetProperty("tablas").EnumerateArray().ToArray();
        Assert.Equal(10, tablas.Length);
        Assert.Equal(1, tablas.Single(tabla => tabla.GetProperty("nombre").GetString() == "AspNetUsers").GetProperty("filas").GetInt64());
    }

    private static async Task<HttpResponseMessage> Entrar(HttpClient cliente, string clave, string? retorno = null)
    {
        var html = await cliente.GetStringAsync("/login");
        return await cliente.PostAsync("/login", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Correo"] = AplicacionPublica.Correo, ["Clave"] = clave,
            ["returnUrl"] = retorno ?? string.Empty, ["__RequestVerificationToken"] = ExtraerToken(html)
        }));
    }

    private static string ExtraerToken(string html) => WebUtility.HtmlDecode(
        Regex.Match(html, "name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"").Groups[1].Value);

    private sealed class AplicacionPublica : WebApplicationFactory<Program>
    {
        public const string Correo = "encargada@example.test";
        public string ClaveInicial { get; } = "Aa1!" + Guid.NewGuid().ToString("N");
        private readonly SqliteConnection _conexion = new(
            $"Data Source=Acceso-{Guid.NewGuid():N};Mode=Memory;Cache=Shared;Pooling=False;Foreign Keys=True");

        public AplicacionPublica() => _conexion.Open();
        public HttpClient CrearCliente() => CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false, BaseAddress = new Uri("https://localhost")
        });

        protected override void ConfigureWebHost(IWebHostBuilder builder) =>
            builder.UseEnvironment("Production")
                .UseSetting("ConnectionStrings:Inventario", _conexion.ConnectionString)
                .UseSetting("Acceso:CorreoInicial", Correo)
                .UseSetting("Acceso:ClaveInicial", ClaveInicial)
                .ConfigureLogging(logging => logging.ClearProviders())
                .ConfigureServices(servicios => servicios.AddDataProtection().UseEphemeralDataProtectionProvider());

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            if (disposing) _conexion.Dispose();
        }
    }
}
