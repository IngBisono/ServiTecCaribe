namespace ServiTec.Servicios.Eventos;

/// <summary>
/// Observer del cierre de órdenes. Se invoca después de confirmar la transacción; agregar una reacción
/// nueva (auditoría, métricas) es registrar otro manejador, sin tocar <c>OrdenService</c>.
/// </summary>
public interface IManejadorOrdenCerrada
{
    Task ManejarAsync(OrdenCerradaEvento evento, CancellationToken ct);
}
