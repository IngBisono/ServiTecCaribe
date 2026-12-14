using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ServiTec.Dominio.Hoteles;

namespace ServiTec.Servicios.Datos.Configuraciones;

internal sealed class HotelConfiguration : IEntityTypeConfiguration<Hotel>
{
    public void Configure(EntityTypeBuilder<Hotel> builder)
    {
        builder.ToTable("Hoteles");
        builder.HasKey(h => h.Id);
        builder.Property(h => h.Nombre).HasMaxLength(120).IsRequired();
        builder.Property(h => h.Email).HasMaxLength(200).IsRequired();
        // Texto y no número: la base se entiende al leerla y reordenar el enum no corrompe los datos.
        builder.Property(h => h.TipoContrato).HasConversion<string>().HasMaxLength(20);
    }
}
