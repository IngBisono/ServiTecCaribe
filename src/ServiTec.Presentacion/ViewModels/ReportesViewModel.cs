using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ServiTec.Servicios.Contratos;

namespace ServiTec.Presentacion.ViewModels;

public sealed partial class ReportesViewModel : ViewModelBase
{
    // Fijos y no de CultureInfo: así la lista no depende de los datos de cultura instalados en el equipo.
    private static readonly string[] _nombresMes =
    [
        "Enero", "Febrero", "Marzo", "Abril", "Mayo", "Junio",
        "Julio", "Agosto", "Septiembre", "Octubre", "Noviembre", "Diciembre",
    ];

    private readonly IReporteService _reporteService;

    public ReportesViewModel(IReporteService reporteService, TimeProvider tiempo)
    {
        _reporteService = reporteService;

        var hoy = tiempo.GetLocalNow();
        _anio = hoy.Year;
        _mes = hoy.Month;
        Anios = [.. Enumerable.Range(hoy.Year - 5, 6)];
        Meses = [.. _nombresMes.Select((nombre, indice) => new OpcionMes(indice + 1, nombre))];
    }

    public IReadOnlyList<int> Anios { get; }

    public IReadOnlyList<OpcionMes> Meses { get; }

    [ObservableProperty]
    private int _anio;

    [ObservableProperty]
    private int _mes;

    [ObservableProperty]
    private IReadOnlyList<HorasPorTecnicoDto> _horasPorTecnico = [];

    [ObservableProperty]
    private IReadOnlyList<EquipoConFallasDto> _equiposConMasFallas = [];

    [ObservableProperty]
    private IReadOnlyList<CostoRepuestosHotelDto> _costoRepuestos = [];

    [ObservableProperty]
    private IReadOnlyList<CostoRepuestosHotelDto> _costoRepuestosAdo = [];

    [ObservableProperty]
    private IReadOnlyList<OrdenVencidaDto> _ordenesVencidas = [];

    // Una consulta tras otra: cada una abre su propio contexto, pero así el orden y los errores son predecibles.
    [RelayCommand]
    private Task GenerarAsync() => EjecutarAsync(async () =>
    {
        HorasPorTecnico = await _reporteService.HorasPorTecnicoAsync(Anio, Mes);
        EquiposConMasFallas = await _reporteService.EquiposConMasFallasAsync(Anio, Mes);
        CostoRepuestos = await _reporteService.CostoRepuestosPorHotelAsync(Anio, Mes);
        CostoRepuestosAdo = await _reporteService.CostoRepuestosPorHotelAdoAsync(Anio, Mes);
        OrdenesVencidas = await _reporteService.OrdenesVencidasAsync();
    });
}

public sealed record OpcionMes(int Numero, string Nombre);
