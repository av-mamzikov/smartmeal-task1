using Microsoft.EntityFrameworkCore;
using SmartMeal.Console.Data.Entities;

namespace SmartMeal.Console.Data;

public class SmartMealDbContext : DbContext
{
    public SmartMealDbContext(DbContextOptions<SmartMealDbContext> options)
        : base(options)
    {
    }

    public DbSet<MenuItemEntity> MenuItems => Set<MenuItemEntity>();

    public DbSet<MenuItemBarcodeEntity> MenuItemBarcodes => Set<MenuItemBarcodeEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(SmartMealDbContext).Assembly);
    }
}
