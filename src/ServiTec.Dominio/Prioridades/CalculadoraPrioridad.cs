using ServiTec.Dominio.Equipos;
using ServiTec.Dominio.Hoteles;
using ServiTec.Dominio.Ordenes;

namespace ServiTec.Dominio.Prioridades;

/// <summary>Combina las reglas registradas: gana la prioridad más alta; si ninguna aplica, Media.</summary>
public sealed class CalculadoraPrioridad(IEnumerable<IReglaPrioridad> reglas)
{
    public const Prioridad PrioridadPorDefecto = Prioridad.Media;

    private readonly IReadOnlyList<IReglaPrioridad> _reglas = reglas.ToList();

    public Prioridad Calcular(Equipo equipo, TipoContrato contrato)
    {
        ArgumentNullException.ThrowIfNull(equipo);
        return _reglas
            .Select(regla => regla.Evaluar(equipo, contrato))
            .OfType<Prioridad>()
            .DefaultIfEmpty(PrioridadPorDefecto)
            .Max();
    }
}
