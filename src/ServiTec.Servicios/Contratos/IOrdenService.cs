using ServiTec.Dominio.Ordenes;

namespace ServiTec.Servicios.Contratos;

public interface IOrdenService
{
    Task<IReadOnlyList<OrdenResumenDto>> ListarAsync(EstadoOrden? estado, CancellationToken ct = default);

    /// <returns>El identificador de la orden creada, con la prioridad ya calculada.</returns>
    Task<int> CrearAsync(NuevaOrdenDto orden, CancellationToken ct = default);

    Task AsignarAsync(int ordenId, int tecnicoId, CancellationToken ct = default);

    Task IniciarAsync(int ordenId, CancellationToken ct = default);

    /// <summary>Cierra la orden, descuenta el inventario y notifica a los observadores una vez guardado.</summary>
    Task CerrarAsync(CierreOrdenDto cierre, CancellationToken ct = default);
}
