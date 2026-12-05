using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TiendaRopa.BD.Datos.Entity;

namespace TiendaRopa.Datos.Configurations;

public class EnvioConfiguration : IEntityTypeConfiguration<Envio>
{
    public void Configure(EntityTypeBuilder<Envio> builder)
    {
        builder.ToTable("Envios");

        builder.Property(e => e.CostoEnvio).HasColumnType("decimal(18,2)");
        builder.Property(e => e.Estado)
            .HasConversion<string>()
            .HasMaxLength(30)
            .IsRequired();

        builder.HasOne(e => e.Venta)
            .WithOne(v => v.Envio)
            .HasForeignKey<Envio>(e => e.VentaId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
