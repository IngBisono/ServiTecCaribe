using ServiTec.Dominio.Equipos;
using ServiTec.Dominio.Hoteles;
using ServiTec.Dominio.Ordenes;

namespace ServiTec.Dominio.Prioridades.Reglas;

/// <summary>Asigna una prioridad a todo equipo de un hotel con el contrato indicado.</summary>
public sealed class ReglaPorContrato(TipoContrato contratoQueAplica, Prioridad prioridad) : IReglaPrioridad
{
    public Prioridad? Evaluar(Equipo equipo, TipoContrato contrato) => contrato == contratoQueAplica ? prioridad : null;
}
