using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ServiTec.Servicios.Contratos;

namespace ServiTec.Presentacion.ViewModels;

public sealed partial class EquiposPorHotelViewModel : ViewModelBase
{
    private readonly IEquipoService _equipoService;

    public EquiposPorHotelViewModel(IEquipoService equipoService)
    {
        _equipoService = equipoService;
    }

    [ObservableProperty]
    private IReadOnlyList<HotelDto> _hoteles = [];

    [ObservableProperty]
    private HotelDto? _hotelSeleccionado;

    [ObservableProperty]
    private IReadOnlyList<EquipoDto> _equipos = [];

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(EnviarAlTallerCommand))]
    [NotifyCanExecuteChangedFor(nameof(RetornarDelTallerCommand))]
    private EquipoDto? _equipoSeleccionado;

    [RelayCommand]
    private Task CargarAsync() => EjecutarAsync(async () =>
    {
        var hotelId = HotelSeleccionado?.Id;
        var anterior = HotelSeleccionado;
        var lista = await _equipoService.ListarHotelesAsync();
        Hoteles = lista;

        var nuevo = lista.FirstOrDefault(h => h.Id == hotelId) ?? lista.FirstOrDefault();

        // Al cambiar el hotel seleccionado se dispara la carga de sus equipos. HotelDto es record (igualdad por valor),
        // así que si la reasignación no cambia el valor el setter no notifica y hay que recargar aquí.
        var sinCambio = Equals(anterior, nuevo);
        HotelSeleccionado = nuevo;
        if (sinCambio && nuevo is not null)
        {
            CargarEquiposCommand.Execute(null);
        }
    });

    // Se permite la ejecución concurrente para que un cambio de hotel durante una carga no se pierda.
    [RelayCommand(AllowConcurrentExecutions = true)]
    private Task CargarEquiposAsync() => EjecutarAsync(() => ActualizarEquiposAsync(EquipoSeleccionado?.Id));

    [RelayCommand(CanExecute = nameof(PuedeEnviarAlTaller))]
    private Task EnviarAlTallerAsync() => EjecutarAsync(async () =>
    {
        var id = EquipoSeleccionado!.Id;
        await _equipoService.EnviarAlTallerAsync(id);
        await ActualizarEquiposAsync(id);
    });

    [RelayCommand(CanExecute = nameof(PuedeRetornarDelTaller))]
    private Task RetornarDelTallerAsync() => EjecutarAsync(async () =>
    {
        var id = EquipoSeleccionado!.Id;
        await _equipoService.RetornarDelTallerAsync(id);
        await ActualizarEquiposAsync(id);
    });

    private bool PuedeEnviarAlTaller() => EquipoSeleccionado is { EsTrasladable: true, EnTaller: false };

    private bool PuedeRetornarDelTaller() => EquipoSeleccionado is { EsTrasladable: true, EnTaller: true };

    partial void OnHotelSeleccionadoChanged(HotelDto? value)
    {
        Equipos = [];
        EquipoSeleccionado = null;
        if (value is not null)
        {
            CargarEquiposCommand.Execute(null);
        }
    }

    private async Task ActualizarEquiposAsync(int? reseleccionarId)
    {
        var hotel = HotelSeleccionado;
        if (hotel is null)
        {
            return;
        }

        var lista = await _equipoService.ListarPorHotelAsync(hotel.Id);

        // Si cambió el hotel durante la consulta, este resultado ya no corresponde.
        if (HotelSeleccionado != hotel)
        {
            return;
        }

        Equipos = lista;
        EquipoSeleccionado = reseleccionarId is { } id ? lista.FirstOrDefault(e => e.Id == id) : null;
    }
}
