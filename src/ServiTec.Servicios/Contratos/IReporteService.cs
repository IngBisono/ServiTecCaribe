namespace ServiTec.Servicios.Contratos;

/// <summary>Reportes mensuales. El período es el mes calendario completo indicado por año y mes.</summary>
public interface IReporteService
{
    Task<IReadOnlyList<HorasPorTecnicoDto>> HorasPorTecnicoAsync(int anio, int mes, CancellationToken ct = default);

    /// <returns>Los 10 equipos con más órdenes correctivas creadas en el período.</returns>
    Task<IReadOnlyList<EquipoConFallasDto>> EquiposConMasFallasAsync(int anio, int mes, CancellationToken ct = default);

    Task<IReadOnlyList<CostoRepuestosHotelDto>> CostoRepuestosPorHotelAsync(int anio, int mes, CancellationToken ct = default);

    /// <summary>Mismo reporte que <see cref="CostoRepuestosPorHotelAsync"/> pero con ADO.NET, para la comparación con EF Core.</summary>
    Task<IReadOnlyList<CostoRepuestosHotelDto>> CostoRepuestosPorHotelAdoAsync(int anio, int mes, CancellationToken ct = default);

    Task<IReadOnlyList<OrdenVencidaDto>> OrdenesVencidasAsync(CancellationToken ct = default);
}
