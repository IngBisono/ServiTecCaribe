using ServiTec.Dominio.Equipos;
using ServiTec.Dominio.Hoteles;
using ServiTec.Dominio.Ordenes;
using ServiTec.Dominio.Prioridades.Reglas;

namespace ServiTec.Dominio.Prioridades;

/// <summary>
/// Catálogo de reglas vigentes acordado con gerencia. Es el único lugar que se edita cuando
/// cambian las reglas: se agrega o quita una línea, sin tocar las demás reglas ni la calculadora.
/// </summary>
public static class ReglasPrioridadIniciales
{
    public static IReadOnlyList<IReglaPrioridad> Crear() =>
    [
        new ReglaPorTipoEquipo<Ascensor>(Prioridad.Alta),
        new ReglaPorTipoEquipo<CamaraFrigorifica>(Prioridad.Alta),
        new ReglaPorContrato(TipoContrato.Premium, Prioridad.Alta),
        new ReglaPorContrato(TipoContrato.Basico, Prioridad.Baja),
        new ReglaPorContrato(TipoContrato.GarantiaFabrica, Prioridad.Media),
    ];
}
