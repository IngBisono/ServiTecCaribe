using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ServiTec.Dominio.Ordenes;
using ServiTec.Servicios.Contratos;

namespace ServiTec.Presentacion.ViewModels;

public sealed partial class OrdenesViewModel : ViewModelBase
{
    private static readonly OpcionFiltroEstado[] _opcionesFiltro =
    [
        new("Todas", null),
        new("Abiertas", EstadoOrden.Abierta),
        new("Asignadas", EstadoOrden.Asignada),
        new("En proceso", EstadoOrden.EnProceso),
        new("Cerradas", EstadoOrden.Cerrada),
    ];

    private readonly IOrdenService _ordenService;
    private readonly IEquipoService _equipos;
    private readonly ICatalogoService _catalogo;

    public OrdenesViewModel(IOrdenService ordenes, IEquipoService equipos, ICatalogoService catalogo)
    {
        _ordenService = ordenes;
        _equipos = equipos;
        _catalogo = catalogo;
    }

    public IReadOnlyList<OpcionFiltroEstado> OpcionesFiltro => _opcionesFiltro;

    public IReadOnlyList<TipoOrden> TiposOrden { get; } = Enum.GetValues<TipoOrden>();

    public ObservableCollection<LineaRepuestoCierre> LineasRepuesto { get; } = [];

    public bool MostrarTemperatura => OrdenSeleccionada?.RegistraTemperatura == true;

    [ObservableProperty]
    private IReadOnlyList<OrdenResumenDto> _ordenes = [];

    [ObservableProperty]
    private IReadOnlyList<HotelDto> _hoteles = [];

    [ObservableProperty]
    private IReadOnlyList<TecnicoDto> _tecnicos = [];

    [ObservableProperty]
    private IReadOnlyList<RepuestoDto> _repuestos = [];

    [ObservableProperty]
    private OpcionFiltroEstado _filtroEstado = _opcionesFiltro[0];

    // Nueva orden

    [ObservableProperty]
    private IReadOnlyList<EquipoDto> _equiposDelHotel = [];

    [ObservableProperty]
    private HotelDto? _hotelNueva;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(CrearCommand))]
    private EquipoDto? _equipoNueva;

    [ObservableProperty]
    private TipoOrden _tipoNueva = TipoOrden.Correctiva;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(CrearCommand))]
    private string _descripcionNueva = string.Empty;

    // Orden seleccionada

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(MostrarTemperatura))]
    [NotifyCanExecuteChangedFor(nameof(AsignarCommand))]
    [NotifyCanExecuteChangedFor(nameof(IniciarCommand))]
    [NotifyCanExecuteChangedFor(nameof(CerrarCommand))]
    private OrdenResumenDto? _ordenSeleccionada;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(AsignarCommand))]
    private TecnicoDto? _tecnicoAsignar;

    // Cierre

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(CerrarCommand))]
    private decimal? _horasCierre;

    [ObservableProperty]
    private decimal? _temperaturaCierre;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(AgregarRepuestoCommand))]
    private RepuestoDto? _repuestoAgregar;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(AgregarRepuestoCommand))]
    private int _cantidadAgregar = 1;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(QuitarRepuestoCommand))]
    private LineaRepuestoCierre? _lineaSeleccionada;

    [RelayCommand]
    private Task CargarAsync() => EjecutarAsync(async () =>
    {
        Hoteles = await _equipos.ListarHotelesAsync();
        Tecnicos = await _catalogo.ListarTecnicosAsync();
        Repuestos = await _catalogo.ListarRepuestosAsync();
        await ActualizarOrdenesAsync(OrdenSeleccionada?.Id);
    });

    // Se permite la ejecución concurrente para que un cambio de filtro durante una carga no se pierda.
    [RelayCommand(AllowConcurrentExecutions = true)]
    private Task RecargarOrdenesAsync() => EjecutarAsync(() => ActualizarOrdenesAsync(OrdenSeleccionada?.Id));

    [RelayCommand(AllowConcurrentExecutions = true)]
    private Task CargarEquiposDelHotelAsync() => EjecutarAsync(async () =>
    {
        var hotel = HotelNueva;
        if (hotel is null)
        {
            return;
        }

        var lista = await _equipos.ListarPorHotelAsync(hotel.Id);

        // Si el usuario cambió de hotel mientras se consultaba, este resultado ya no corresponde.
        if (HotelNueva == hotel)
        {
            EquiposDelHotel = lista;
        }
    });

    [RelayCommand(CanExecute = nameof(PuedeCrear))]
    private Task CrearAsync() => EjecutarAsync(async () =>
    {
        var nueva = new NuevaOrdenDto(EquipoNueva!.Id, TipoNueva, DescripcionNueva.Trim());
        var id = await _ordenService.CrearAsync(nueva);

        LimpiarFormularioNueva();
        await ActualizarOrdenesAsync(id);
    });

    [RelayCommand(CanExecute = nameof(PuedeAsignar))]
    private Task AsignarAsync() => EjecutarAsync(async () =>
    {
        var id = OrdenSeleccionada!.Id;
        await _ordenService.AsignarAsync(id, TecnicoAsignar!.Id);
        await ActualizarOrdenesAsync(id);
    });

    [RelayCommand(CanExecute = nameof(PuedeIniciar))]
    private Task IniciarAsync() => EjecutarAsync(async () =>
    {
        var id = OrdenSeleccionada!.Id;
        await _ordenService.IniciarAsync(id);
        await ActualizarOrdenesAsync(id);
    });

    [RelayCommand(CanExecute = nameof(PuedeAgregarRepuesto))]
    private void AgregarRepuesto()
    {
        var repuesto = RepuestoAgregar!;
        var existente = LineasRepuesto.FirstOrDefault(l => l.Repuesto.Id == repuesto.Id);
        if (existente is null)
        {
            LineasRepuesto.Add(new LineaRepuestoCierre(repuesto, CantidadAgregar));
        }
        else
        {
            // Un mismo repuesto no se repite en la lista: se acumula la cantidad.
            var posicion = LineasRepuesto.IndexOf(existente);
            LineasRepuesto[posicion] = existente with { Cantidad = existente.Cantidad + CantidadAgregar };
        }

        RepuestoAgregar = null;
        CantidadAgregar = 1;
    }

    [RelayCommand(CanExecute = nameof(PuedeQuitarRepuesto))]
    private void QuitarRepuesto()
    {
        LineasRepuesto.Remove(LineaSeleccionada!);
    }

    [RelayCommand(CanExecute = nameof(PuedeCerrar))]
    private Task CerrarAsync() => EjecutarAsync(async () =>
    {
        var id = OrdenSeleccionada!.Id;
        var repuestos = LineasRepuesto
            .Select(l => new RepuestoCantidadDto(l.Repuesto.Id, l.Cantidad))
            .ToList();
        var temperatura = MostrarTemperatura ? TemperaturaCierre : null;

        await _ordenService.CerrarAsync(new CierreOrdenDto(id, HorasCierre!.Value, repuestos, temperatura));

        // El cierre descuenta inventario: el catálogo mostrado dejaría de ser verdad.
        Repuestos = await _catalogo.ListarRepuestosAsync();
        await ActualizarOrdenesAsync(id);
    });

    private bool PuedeCrear() => EquipoNueva is not null && !string.IsNullOrWhiteSpace(DescripcionNueva);

    private bool PuedeAsignar() => OrdenSeleccionada?.Estado == EstadoOrden.Abierta && TecnicoAsignar is not null;

    private bool PuedeIniciar() => OrdenSeleccionada?.Estado == EstadoOrden.Asignada;

    private bool PuedeAgregarRepuesto() => RepuestoAgregar is not null && CantidadAgregar > 0;

    private bool PuedeQuitarRepuesto() => LineaSeleccionada is not null;

    private bool PuedeCerrar() => OrdenSeleccionada?.Estado == EstadoOrden.EnProceso && HorasCierre is > 0;

    partial void OnFiltroEstadoChanged(OpcionFiltroEstado value) => RecargarOrdenesCommand.Execute(null);

    partial void OnHotelNuevaChanged(HotelDto? value)
    {
        EquipoNueva = null;
        EquiposDelHotel = [];
        if (value is not null)
        {
            CargarEquiposDelHotelCommand.Execute(null);
        }
    }

    partial void OnOrdenSeleccionadaChanged(OrdenResumenDto? value)
    {
        // Los datos de asignación y cierre pertenecen a la orden anterior.
        TecnicoAsignar = null;
        HorasCierre = null;
        TemperaturaCierre = null;
        RepuestoAgregar = null;
        CantidadAgregar = 1;
        LineasRepuesto.Clear();
    }

    private async Task ActualizarOrdenesAsync(int? reseleccionarId)
    {
        var estado = FiltroEstado.Estado;
        var lista = await _ordenService.ListarAsync(estado);

        // Si el filtro cambió durante la consulta, otra recarga más reciente se encarga de la lista.
        if (FiltroEstado.Estado != estado)
        {
            return;
        }

        Ordenes = lista;
        OrdenSeleccionada = reseleccionarId is { } id ? lista.FirstOrDefault(o => o.Id == id) : null;
    }

    private void LimpiarFormularioNueva()
    {
        HotelNueva = null;
        EquipoNueva = null;
        TipoNueva = TipoOrden.Correctiva;
        DescripcionNueva = string.Empty;
    }
}
