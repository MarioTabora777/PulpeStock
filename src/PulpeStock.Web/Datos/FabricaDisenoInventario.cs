using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace PulpeStock.Web.Datos;

public sealed class FabricaDisenoInventario : IDesignTimeDbContextFactory<InventarioDbContext>
{
    public InventarioDbContext CreateDbContext(string[] args) => new(
        new DbContextOptionsBuilder<InventarioDbContext>()
            .UseSqlite("Data Source=pulpestock.db;Foreign Keys=True").Options);
}
