using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;

namespace ServiTec.Presentacion.ViewModels;

public sealed class MainViewModel : ObservableObject
{
    public MainViewModel(OrdenesViewModel ordenes, EquiposPorHotelViewModel equipos, ReportesViewModel reportes)
    {
        Ordenes = ordenes;
        Equipos = equipos;
        Reportes = reportes;

        foreach (var seccion in new ViewModelBase[] { ordenes, equipos, reportes })
        {
            seccion.PropertyChanged += AlCambiarSeccion;
        }
    }

    public OrdenesViewModel Ordenes { get; }

    public EquiposPorHotelViewModel Equipos { get; }

    public ReportesViewModel Reportes { get; }

    public bool EstaOcupado => Ordenes.EstaOcupado || Equipos.EstaOcupado || Reportes.EstaOcupado;

    /// <summary>Carga inicial de las tres secciones; la invoca la aplicación una vez mostrada la ventana.</summary>
    public async Task InicializarAsync()
    {
        await Ordenes.CargarCommand.ExecuteAsync(null);
        await Equipos.CargarCommand.ExecuteAsync(null);
        await Reportes.GenerarCommand.ExecuteAsync(null);
    }

    private void AlCambiarSeccion(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(ViewModelBase.EstaOcupado))
        {
            OnPropertyChanged(nameof(EstaOcupado));
        }
    }
}
