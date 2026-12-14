using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ServiTec.Dominio.Equipos;

namespace ServiTec.Servicios.Datos.Configuraciones;

// EF Core no descubre subtipos por sí solo: cada uno se declara aquí. Las columnas propias del subtipo
// quedan nulables en la tabla compartida (costo aceptado de TPH).

internal sealed class AireAcondicionadoConfiguration : IEntityTypeConfiguration<AireAcondicionado>
{
    public void Configure(EntityTypeBuilder<AireAcondicionado> builder) => builder.Property(e => e.EnTaller);
}

internal sealed class CalderaConfiguration : IEntityTypeConfiguration<Caldera>
{
    public void Configure(EntityTypeBuilder<Caldera> builder)
    {
    }
}

internal sealed class AscensorConfiguration : IEntityTypeConfiguration<Ascensor>
{
    public void Configure(EntityTypeBuilder<Ascensor> builder)
    {
    }
}

internal sealed class CamaraFrigorificaConfiguration : IEntityTypeConfiguration<CamaraFrigorifica>
{
    public void Configure(EntityTypeBuilder<CamaraFrigorifica> builder)
    {
        builder.Property(e => e.TemperaturaMinima).HasPrecision(5, 2);
        builder.Property(e => e.TemperaturaMaxima).HasPrecision(5, 2);
    }
}

internal sealed class PlantaElectricaConfiguration : IEntityTypeConfiguration<PlantaElectrica>
{
    public void Configure(EntityTypeBuilder<PlantaElectrica> builder) =>
        builder.Property(e => e.HorasUsoDiario).HasPrecision(4, 2);
}
