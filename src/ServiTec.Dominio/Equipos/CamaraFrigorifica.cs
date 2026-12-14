using ServiTec.Dominio.Comun;
using ServiTec.Dominio.Equipos.Capacidades;
using ServiTec.Dominio.Hoteles;

namespace ServiTec.Dominio.Equipos;

public class CamaraFrigorifica : Equipo, IRegistraTemperatura
{
    private const int DiasEntreMantenimientos = 30;

    private CamaraFrigorifica() { } // EF Core

    public CamaraFrigorifica(Hotel hotel, string numeroSerie, string marca, string ubicacion, DateOnly fechaInstalacion, DateOnly hoy,
        decimal temperaturaMinima, decimal temperaturaMaxima)
        : base(hotel, numeroSerie, marca, ubicacion, fechaInstalacion, hoy)
    {
        Validar.Que(temperaturaMinima < temperaturaMaxima, "La temperatura mínima debe ser menor que la máxima.");
        TemperaturaMinima = temperaturaMinima;
        TemperaturaMaxima = temperaturaMaxima;
    }

    public override string NombreTipo => "Cámara frigorífica";

    public decimal TemperaturaMinima { get; private set; }
    public decimal TemperaturaMaxima { get; private set; }

    public bool EsTemperaturaAceptable(decimal temperatura) =>
        temperatura >= TemperaturaMinima && temperatura <= TemperaturaMaxima;

    protected override DateOnly CalcularSiguiente(DateOnly fechaBase) => fechaBase.AddDays(DiasEntreMantenimientos);
}
