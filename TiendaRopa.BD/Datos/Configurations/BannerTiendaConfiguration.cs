using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TiendaRopa.BD.Datos.Entity;

namespace TiendaRopa.Datos.Configurations;

public class BannerTiendaConfiguration : IEntityTypeConfiguration<BannerTienda>
{
    public void Configure(EntityTypeBuilder<BannerTienda> builder)
    {
        builder.ToTable("BannersTienda");
        builder.Property(b => b.Titulo).HasMaxLength(150).IsRequired();
        builder.Property(b => b.Texto).HasMaxLength(500);
        builder.Property(b => b.UrlImagen).HasColumnType("text").IsRequired();
        builder.Property(b => b.UrlDestino).HasMaxLength(1000);
        builder.HasIndex(b => new { b.Habilitado, b.Orden });

        builder.HasOne(b => b.Producto)
            .WithMany()
            .HasForeignKey(b => b.ProductoId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(b => b.Promocion)
            .WithMany()
            .HasForeignKey(b => b.PromocionId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
