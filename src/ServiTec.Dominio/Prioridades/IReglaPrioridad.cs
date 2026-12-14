using ServiTec.Dominio.Equipos;
using ServiTec.Dominio.Hoteles;
using ServiTec.Dominio.Ordenes;

namespace ServiTec.Dominio.Prioridades;

/// <summary>
/// Strategy: cada regla de prioridad es una clase independiente. Añadir una regla nueva es crear una
/// clase y registrarla; no se modifica ninguna regla existente ni la calculadora.
/// </summary>
public interface IReglaPrioridad
{
    /// <returns>La prioridad que exige la regla, o <c>null</c> si la regla no aplica.</returns>
    Prioridad? Evaluar(Equipo equipo, TipoContrato contrato);
}
