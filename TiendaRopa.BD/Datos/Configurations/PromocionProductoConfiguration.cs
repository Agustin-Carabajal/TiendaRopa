using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TiendaRopa.BD.Datos.Entity;

namespace TiendaRopa.Datos.Configurations;

public class PromocionProductoConfiguration : IEntityTypeConfiguration<PromocionProducto>
{
    public void Configure(EntityTypeBuilder<PromocionProducto> builder)
    {
        builder.ToTable("PromocionesProductos");
        builder.HasIndex(x => new { x.PromocionId, x.ProductoId }).IsUnique();

        builder.HasOne(x => x.Promocion)
            .WithMany(p => p.Productos)
            .HasForeignKey(x => x.PromocionId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Producto)
            .WithMany()
            .HasForeignKey(x => x.ProductoId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
