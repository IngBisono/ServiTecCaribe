using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ServiTec.Dominio.Ordenes;

namespace ServiTec.Servicios.Datos.Configuraciones;

internal sealed class OrdenTrabajoConfiguration : IEntityTypeConfiguration<OrdenTrabajo>
{
    public void Configure(EntityTypeBuilder<OrdenTrabajo> builder)
    {
        builder.ToTable("Ordenes");
        builder.HasKey(o => o.Id);
        builder.Property(o => o.Descripcion).HasMaxLength(500).IsRequired();
        builder.Property(o => o.Tipo).HasConversion<string>().HasMaxLength(20);
        builder.Property(o => o.Estado).HasConversion<string>().HasMaxLength(20);
        builder.Property(o => o.Prioridad).HasConversion<string>().HasMaxLength(20);
        builder.Property(o => o.HorasTrabajadas).HasPrecision(8, 2);
        builder.Property(o => o.TemperaturaRegistrada).HasPrecision(5, 2);

        builder.HasOne(o => o.Equipo).WithMany().HasForeignKey(o => o.EquipoId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(o => o.Tecnico).WithMany().HasForeignKey(o => o.TecnicoId).IsRequired(false)
            .OnDelete(DeleteBehavior.Restrict);

        // La orden expone la colección de solo lectura; EF la llena a través del campo privado.
        builder.HasMany(o => o.RepuestosUsados).WithOne().HasForeignKey(r => r.OrdenTrabajoId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(o => o.RepuestosUsados).UsePropertyAccessMode(PropertyAccessMode.Field);

        // Índices pensados para decenas de miles de órdenes: cada uno corresponde a un filtro de listado o reporte.
        builder.HasIndex(o => new { o.Estado, o.FechaLimite });
        builder.HasIndex(o => o.FechaCierre);
        builder.HasIndex(o => new { o.Tipo, o.FechaCreacion });
    }
}
