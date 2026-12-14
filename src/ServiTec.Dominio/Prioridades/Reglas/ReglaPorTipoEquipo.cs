using ServiTec.Dominio.Equipos;
using ServiTec.Dominio.Hoteles;
using ServiTec.Dominio.Ordenes;

namespace ServiTec.Dominio.Prioridades.Reglas;

/// <summary>Asigna una prioridad a todo equipo del tipo <typeparamref name="TEquipo"/>, sin importar el contrato.</summary>
public sealed class ReglaPorTipoEquipo<TEquipo>(Prioridad prioridad) : IReglaPrioridad
    where TEquipo : Equipo
{
    public Prioridad? Evaluar(Equipo equipo, TipoContrato contrato) => equipo is TEquipo ? prioridad : null;
}
