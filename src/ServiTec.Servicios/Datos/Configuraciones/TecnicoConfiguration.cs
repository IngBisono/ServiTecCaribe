using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ServiTec.Dominio.Tecnicos;

namespace ServiTec.Servicios.Datos.Configuraciones;

internal sealed class TecnicoConfiguration : IEntityTypeConfiguration<Tecnico>
{
    public void Configure(EntityTypeBuilder<Tecnico> builder)
    {
        builder.ToTable("Tecnicos");
        builder.HasKey(t => t.Id);
        builder.Property(t => t.Nombre).HasMaxLength(120).IsRequired();
    }
}
