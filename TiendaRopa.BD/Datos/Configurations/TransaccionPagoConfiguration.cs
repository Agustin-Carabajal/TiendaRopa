using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TiendaRopa.BD.Datos.Entity;

namespace TiendaRopa.Datos.Configurations;

public class TransaccionPagoConfiguration : IEntityTypeConfiguration<TransaccionPago>
{
    public void Configure(EntityTypeBuilder<TransaccionPago> builder)
    {
        builder.ToTable("TransaccionesPago");
        builder.Property(t => t.Proveedor).HasMaxLength(40).IsRequired();
        builder.Property(t => t.IdentificadorExterno).HasMaxLength(150);
        builder.Property(t => t.Estado).HasMaxLength(50).IsRequired();
        builder.Property(t => t.MetodoPago).HasMaxLength(50);
        builder.Property(t => t.ClaveIdempotencia).HasMaxLength(100).IsRequired();
        builder.Property(t => t.Monto).HasColumnType("decimal(18,2)");
        builder.HasIndex(t => t.ClaveIdempotencia).IsUnique();
        builder.HasIndex(t => new { t.Proveedor, t.IdentificadorExterno });
        builder.HasIndex(t => t.VentaId);

        builder.HasOne(t => t.Venta)
            .WithMany()
            .HasForeignKey(t => t.VentaId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
