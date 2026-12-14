using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ServiTec.Dominio.Ordenes;

namespace ServiTec.Servicios.Datos.Configuraciones;

internal sealed class RepuestoUsadoConfiguration : IEntityTypeConfiguration<RepuestoUsado>
{
    public void Configure(EntityTypeBuilder<RepuestoUsado> builder)
    {
        builder.ToTable("RepuestosUsados");
        builder.HasKey(r => r.Id);
        builder.Property(r => r.CostoUnitario).HasPrecision(18, 2);
        builder.Ignore(r => r.Costo);
        builder.HasOne(r => r.Repuesto).WithMany().HasForeignKey(r => r.RepuestoId).OnDelete(DeleteBehavior.Restrict);
    }
}
