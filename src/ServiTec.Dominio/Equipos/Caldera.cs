using ServiTec.Dominio.Equipos.Capacidades;
using ServiTec.Dominio.Hoteles;

namespace ServiTec.Dominio.Equipos;

public class Caldera : Equipo, IRequiereCertificacion
{
    private const int DiasEntreMantenimientos = 180;

    private Caldera() { } // EF Core

    public Caldera(Hotel hotel, string numeroSerie, string marca, string ubicacion, DateOnly fechaInstalacion, DateOnly hoy)
        : base(hotel, numeroSerie, marca, ubicacion, fechaInstalacion, hoy) { }

    public override string NombreTipo => "Caldera";

    protected override DateOnly CalcularSiguiente(DateOnly fechaBase) => fechaBase.AddDays(DiasEntreMantenimientos);
}
