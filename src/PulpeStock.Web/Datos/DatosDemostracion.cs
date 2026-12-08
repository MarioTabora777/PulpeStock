using Microsoft.EntityFrameworkCore;
using PulpeStock.Web.Inventario;

namespace PulpeStock.Web.Datos;

public static class DatosDemostracion
{
    public static async Task AgregarSiEstaVacioAsync(InventarioDbContext db, TimeProvider reloj)
    {
        if (await db.Productos.AnyAsync()) return;
        var azucar = new Producto("Azúcar", "Ejemplo", "Bolsa de 1 libra", null);
        var arroz = new Producto("Arroz", "Ejemplo", "Bolsa de 1 libra", null);
        var frijoles = new Producto("Frijoles rojos", "Ejemplo", "Bolsa de 1 libra", null);
        azucar.ConfigurarMinimo(3);
        arroz.ConfigurarMinimo(5);
        frijoles.ConfigurarMinimo(4);
        db.Productos.AddRange(azucar, arroz, frijoles);
        await db.SaveChangesAsync();
        var fecha = reloj.GetUtcNow().UtcDateTime;
        db.Conteos.AddRange(new ConteoInventario(azucar.Id, 6, [], fecha),
            new ConteoInventario(arroz.Id, 2, [], fecha), new ConteoInventario(frijoles.Id, 0, [], fecha));
        await db.SaveChangesAsync();
    }
}
