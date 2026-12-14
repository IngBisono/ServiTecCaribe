namespace ServiTec.Dominio.Equipos.Capacidades;

/// <summary>Equipo que exige registrar la temperatura en cada visita.</summary>
public interface IRegistraTemperatura
{
    decimal TemperaturaMinima { get; }
    decimal TemperaturaMaxima { get; }
    bool EsTemperaturaAceptable(decimal temperatura);
}
