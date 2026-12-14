using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ServiTec.Dominio.Equipos;

namespace ServiTec.Servicios.Datos.Configuraciones;

/// <summary>TPH: una sola tabla Equipos; el discriminador guarda el nombre de la clase concreta.</summary>
internal sealed class EquipoConfiguration : IEntityTypeConfiguration<Equipo>
{
    public void Configure(EntityTypeBuilder<Equipo> builder)
    {
        builder.ToTable("Equipos");
        builder.HasKey(e => e.Id);
        builder.Property(e => e.NumeroSerie).HasMaxLength(50).IsRequired();
        builder.Property(e => e.Marca).HasMaxLength(80).IsRequired();
        builder.Property(e => e.Ubicacion).HasMaxLength(120).IsRequired();
        builder.Ignore(e => e.NombreTipo);
        builder.HasIndex(e => e.NumeroSerie).IsUnique();

        builder.HasOne(e => e.Hotel).WithMany().HasForeignKey(e => e.HotelId).OnDelete(DeleteBehavior.Restrict);

        builder.HasDiscriminator<string>("TipoEquipo")
            .HasValue<AireAcondicionado>(nameof(AireAcondicionado))
            .HasValue<Caldera>(nameof(Caldera))
            .HasValue<Ascensor>(nameof(Ascensor))
            .HasValue<CamaraFrigorifica>(nameof(CamaraFrigorifica))
            .HasValue<PlantaElectrica>(nameof(PlantaElectrica));
        builder.Property<string>("TipoEquipo").HasMaxLength(30);
    }
}
