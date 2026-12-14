using ServiTec.Servicios.Contratos;
using ServiTec.Servicios.Datos;

namespace ServiTec.Servicios.Servicios;

/// <summary>Los reportes no usan unidad de trabajo: cada *CD abre su propio contexto de solo lectura por llamada.</summary>
internal sealed class ReporteService(IReportesCD reportes, IReportesAdoCD reportesAdo, TimeProvider tiempo) : IReporteService
{
    public Task<IReadOnlyList<HorasPorTecnicoDto>> HorasPorTecnicoAsync(int anio, int mes, CancellationToken ct = default)
    {
        var (desde, hasta) = Periodo.DeMes(anio, mes);
        return reportes.HorasPorTecnicoAsync(desde, hasta, ct);
    }

    public Task<IReadOnlyList<EquipoConFallasDto>> EquiposConMasFallasAsync(int anio, int mes, CancellationToken ct = default)
    {
        var (desde, hasta) = Periodo.DeMes(anio, mes);
        return reportes.EquiposConMasFallasAsync(desde, hasta, ct);
    }

    public Task<IReadOnlyList<CostoRepuestosHotelDto>> CostoRepuestosPorHotelAsync(int anio, int mes, CancellationToken ct = default)
    {
        var (desde, hasta) = Periodo.DeMes(anio, mes);
        return reportes.CostoRepuestosPorHotelAsync(desde, hasta, ct);
    }

    public Task<IReadOnlyList<CostoRepuestosHotelDto>> CostoRepuestosPorHotelAdoAsync(int anio, int mes, CancellationToken ct = default)
    {
        var (desde, hasta) = Periodo.DeMes(anio, mes);
        return reportesAdo.CostoRepuestosPorHotelAsync(desde, hasta, ct);
    }

    public Task<IReadOnlyList<OrdenVencidaDto>> OrdenesVencidasAsync(CancellationToken ct = default) =>
        reportes.OrdenesVencidasAsync(tiempo.GetLocalNow().DateTime, ct);
}
