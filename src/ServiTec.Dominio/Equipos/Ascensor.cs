using ServiTec.Dominio.Equipos.Capacidades;
using ServiTec.Dominio.Hoteles;

namespace ServiTec.Dominio.Equipos;

public class Ascensor : Equipo, IRequiereCertificacion
{
    private Ascensor() { } // EF Core

    public Ascensor(Hotel hotel, string numeroSerie, string marca, string ubicacion, DateOnly fechaInstalacion, DateOnly hoy)
        : base(hotel, numeroSerie, marca, ubicacion, fechaInstalacion, hoy) { }

    public override string NombreTipo => "Ascensor";

    /// <summary>Inspección mensual de calendario: el día 1 del mes siguiente a la fecha base.</summary>
    protected override DateOnly CalcularSiguiente(DateOnly fechaBase) =>
        new DateOnly(fechaBase.Year, fechaBase.Month, 1).AddMonths(1);
}
