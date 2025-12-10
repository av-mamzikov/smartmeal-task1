using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SmartMeal.Console.Data.Entities;

namespace SmartMeal.Console.Data.Configurations;

public class MenuItemBarcodeConfiguration : IEntityTypeConfiguration<MenuItemBarcodeEntity>
{
    public void Configure(EntityTypeBuilder<MenuItemBarcodeEntity> builder)
    {
        builder.ToTable("menu_item_barcodes");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasColumnName("id")
            .ValueGeneratedOnAdd();

        builder.Property(x => x.Value)
            .HasColumnName("value")
            .IsRequired();

        builder.Property(x => x.MenuItemId)
            .HasColumnName("menu_item_id")
            .IsRequired();

        builder.HasIndex(x => new { x.MenuItemId, x.Value })
            .IsUnique();
    }
}
