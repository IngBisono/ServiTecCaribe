using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ServiTec.Dominio.Inventario;

namespace ServiTec.Servicios.Datos.Configuraciones;

internal sealed class RepuestoConfiguration : IEntityTypeConfiguration<Repuesto>
{
    public void Configure(EntityTypeBuilder<Repuesto> builder)
    {
        builder.ToTable("Repuestos");
        builder.HasKey(r => r.Id);
        builder.Property(r => r.Codigo).HasMaxLength(30).IsRequired();
        builder.Property(r => r.Nombre).HasMaxLength(120).IsRequired();
        builder.Property(r => r.CostoUnitario).HasPrecision(18, 2);
        builder.HasIndex(r => r.Codigo).IsUnique();
    }
}
