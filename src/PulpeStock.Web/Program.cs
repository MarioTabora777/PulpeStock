using System.Globalization;
using Microsoft.AspNetCore.Localization;
using Microsoft.EntityFrameworkCore;
using PulpeStock.Web.Datos;
using PulpeStock.Web.Seguridad;
using Microsoft.AspNetCore.DataProtection;

var builder = WebApplication.CreateBuilder(args);
var conexion = builder.Configuration.GetConnectionString("Inventario")
    ?? throw new InvalidOperationException("Falta la conexión de Inventario.");

builder.Services.AddControllersWithViews(opciones =>
{
    opciones.ModelBindingMessageProvider.SetAttemptedValueIsInvalidAccessor(
        (_, campo) => $"Revisá el valor de {campo}.");
});
builder.Services.AddDbContext<InventarioDbContext>(opciones => opciones.UseSqlite(conexion));
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AgregarAcceso(builder.Environment);
var directorioClaves = builder.Configuration["Acceso:DirectorioClaves"];
if (!string.IsNullOrWhiteSpace(directorioClaves))
{
    Directory.CreateDirectory(directorioClaves);
    builder.Services.AddDataProtection().SetApplicationName("PulpeStock")
        .PersistKeysToFileSystem(new DirectoryInfo(directorioClaves));
}

var app = builder.Build();

await using (var scope = app.Services.CreateAsyncScope())
{
    var db = scope.ServiceProvider.GetRequiredService<InventarioDbContext>();
    await db.Database.MigrateAsync();
    await scope.ServiceProvider.PrepararUsuarioInicialAsync(builder.Configuration);
    if (builder.Configuration.GetValue<bool>("Demostracion:Habilitada"))
    {
        await DatosDemostracion.AgregarSiEstaVacioAsync(db, scope.ServiceProvider.GetRequiredService<TimeProvider>());
    }
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/error/500");
}

var cultura = CultureInfo.GetCultureInfo("es-HN");
app.UseRequestLocalization(new RequestLocalizationOptions
{
    DefaultRequestCulture = new RequestCulture(cultura),
    SupportedCultures = [cultura],
    SupportedUICultures = [cultura]
});
app.UseMiddleware<CabecerasSeguridad>();
app.UseStatusCodePagesWithReExecute("/error/{0}");
app.UseStaticFiles();
app.UseRouting();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllerRoute("default", "{controller=Productos}/{action=Index}/{id?}");

await app.RunAsync();

public partial class Program
{
    protected Program() { }
}
