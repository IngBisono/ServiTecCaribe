using ServiTec.Dominio.Equipos;
using ServiTec.Dominio.Inventario;
using ServiTec.Dominio.Ordenes;
using ServiTec.Dominio.Tecnicos;
using ServiTec.Servicios.Contratos;

namespace ServiTec.Servicios.Datos;

// Cada interfaz expone solo lo que los servicios usan (segregación de interfaces).
// Los métodos que devuelven entidades las entregan con seguimiento para que el dominio las modifique;
// los que devuelven DTOs son de solo lectura.

internal interface IOrdenesCD
{
    Task<IReadOnlyList<OrdenResumenDto>> ListarAsync(EstadoOrden? estado, DateTime ahora, CancellationToken ct);
    Task<OrdenTrabajo?> ObtenerAsync(int id, CancellationToken ct);

    /// <summary>La orden con su equipo: el dominio lo necesita para verificar la certificación al asignar.</summary>
    Task<OrdenTrabajo?> ObtenerConEquipoAsync(int id, CancellationToken ct);

    /// <summary>La orden con equipo, hotel y repuestos usados: todo lo que necesita el cierre y su notificación.</summary>
    Task<OrdenTrabajo?> ObtenerParaCerrarAsync(int id, CancellationToken ct);

    void Agregar(OrdenTrabajo orden);
}

internal interface IEquiposCD
{
    Task<Equipo?> ObtenerConHotelAsync(int id, CancellationToken ct);
    Task<IReadOnlyList<EquipoDto>> ListarPorHotelAsync(int hotelId, CancellationToken ct);
}

internal interface IHotelesCD
{
    Task<IReadOnlyList<HotelDto>> ListarAsync(CancellationToken ct);
}

internal interface ITecnicosCD
{
    Task<Tecnico?> ObtenerAsync(int id, CancellationToken ct);
    Task<IReadOnlyList<TecnicoDto>> ListarAsync(DateOnly hoy, CancellationToken ct);
}

internal interface IRepuestosCD
{
    Task<IReadOnlyList<Repuesto>> ObtenerPorIdsAsync(IReadOnlyCollection<int> ids, CancellationToken ct);
    Task<IReadOnlyList<RepuestoDto>> ListarAsync(CancellationToken ct);
}

/// <summary>Reportes con EF Core / LINQ. El período es [desde, hasta).</summary>
internal interface IReportesCD
{
    Task<IReadOnlyList<HorasPorTecnicoDto>> HorasPorTecnicoAsync(DateTime desde, DateTime hasta, CancellationToken ct);
    Task<IReadOnlyList<EquipoConFallasDto>> EquiposConMasFallasAsync(DateTime desde, DateTime hasta, CancellationToken ct);
    Task<IReadOnlyList<CostoRepuestosHotelDto>> CostoRepuestosPorHotelAsync(DateTime desde, DateTime hasta, CancellationToken ct);
    Task<IReadOnlyList<OrdenVencidaDto>> OrdenesVencidasAsync(DateTime ahora, CancellationToken ct);
}

/// <summary>El reporte de costos con ADO.NET puro, para comparar con la versión de EF Core.</summary>
internal interface IReportesAdoCD
{
    Task<IReadOnlyList<CostoRepuestosHotelDto>> CostoRepuestosPorHotelAsync(DateTime desde, DateTime hasta, CancellationToken ct);
}

internal interface IUnidadTrabajo : IAsyncDisposable
{
    IOrdenesCD Ordenes { get; }
    IEquiposCD Equipos { get; }
    IHotelesCD Hoteles { get; }
    ITecnicosCD Tecnicos { get; }
    IRepuestosCD Repuestos { get; }

    /// <summary>Confirma todos los cambios pendientes en una sola transacción.</summary>
    Task GuardarAsync(CancellationToken ct);
}

/// <summary>Crea una unidad de trabajo (y con ella un DbContext) por operación de servicio.</summary>
internal interface IUnidadTrabajoFactory
{
    IUnidadTrabajo Crear();
}
