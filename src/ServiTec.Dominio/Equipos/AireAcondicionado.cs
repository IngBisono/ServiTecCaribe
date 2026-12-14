using ServiTec.Dominio.Comun;
using ServiTec.Dominio.Equipos.Capacidades;
using ServiTec.Dominio.Hoteles;

namespace ServiTec.Dominio.Equipos;

public class AireAcondicionado : Equipo, ITrasladable
{
    private const int DiasEntreMantenimientos = 90;

    private AireAcondicionado() { } // EF Core

    public AireAcondicionado(Hotel hotel, string numeroSerie, string marca, string ubicacion, DateOnly fechaInstalacion, DateOnly hoy)
        : base(hotel, numeroSerie, marca, ubicacion, fechaInstalacion, hoy) { }

    public override string NombreTipo => "Aire acondicionado";

    public bool EnTaller { get; private set; }

    public void EnviarAlTaller()
    {
        Validar.Que(!EnTaller, "El equipo ya está en el taller.");
        EnTaller = true;
    }

    public void RetornarDelTaller()
    {
        Validar.Que(EnTaller, "El equipo no está en el taller.");
        EnTaller = false;
    }

    protected override DateOnly CalcularSiguiente(DateOnly fechaBase) => fechaBase.AddDays(DiasEntreMantenimientos);
}
