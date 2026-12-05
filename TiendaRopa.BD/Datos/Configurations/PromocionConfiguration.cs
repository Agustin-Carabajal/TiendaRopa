using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TiendaRopa.BD.Datos.Entity;

namespace TiendaRopa.Datos.Configurations;

public class PromocionConfiguration : IEntityTypeConfiguration<Promocion>
{
    public void Configure(EntityTypeBuilder<Promocion> builder)
    {
        builder.ToTable("Promociones");
        builder.Property(p => p.Nombre).HasMaxLength(120).IsRequired();
        builder.Property(p => p.Descripcion).HasMaxLength(500);
        builder.Property(p => p.Tipo).HasConversion<string>().HasMaxLength(30).IsRequired();
        builder.Property(p => p.Valor).HasColumnType("decimal(18,2)");
        builder.HasIndex(p => new { p.Habilitada, p.FechaInicio, p.FechaFin });
    }
}
