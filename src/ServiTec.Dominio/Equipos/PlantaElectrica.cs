using ServiTec.Dominio.Comun;
using ServiTec.Dominio.Hoteles;

namespace ServiTec.Dominio.Equipos;

public class PlantaElectrica : Equipo
{
    private const decimal HorasOperacionEntreMantenimientos = 250m;
    private const int TopeDias = 180;

    private PlantaElectrica() { } // EF Core

    public PlantaElectrica(Hotel hotel, string numeroSerie, string marca, string ubicacion, DateOnly fechaInstalacion, DateOnly hoy,
        decimal horasUsoDiario)
        : base(hotel, numeroSerie, marca, ubicacion, fechaInstalacion, hoy)
    {
        Validar.Que(horasUsoDiario is > 0 and <= 24, "Las horas de uso diario deben estar entre 0 y 24.");
        HorasUsoDiario = horasUsoDiario;
    }

    public override string NombreTipo => "Planta eléctrica";

    public decimal HorasUsoDiario { get; private set; }

    /// <summary>
    /// Cada 250 horas de operación según el uso diario. El tope de 180 días evita que una planta de
    /// respaldo casi sin uso pase años sin revisión.
    /// </summary>
    protected override DateOnly CalcularSiguiente(DateOnly fechaBase)
    {
        var dias = (int)Math.Ceiling(HorasOperacionEntreMantenimientos / HorasUsoDiario);
        return fechaBase.AddDays(Math.Min(dias, TopeDias));
    }
}
