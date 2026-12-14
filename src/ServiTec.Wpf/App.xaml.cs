using System.IO;
using System.Windows;
using System.Windows.Markup;
using System.Windows.Threading;
using Microsoft.Extensions.DependencyInjection;
using ServiTec.Presentacion.ViewModels;
using ServiTec.Servicios.DependencyInjection;
using VentanaPrincipal = ServiTec.Wpf.MainWindow;

namespace ServiTec.Wpf;

/// <summary>Raíz de composición: el único lugar que conoce todas las capas.</summary>
public partial class App : Application
{
    private ServiceProvider? _proveedor;

    public App()
    {
        // Sin esto WPF formatea fechas y números con en-US sin importar la configuración regional.
        FrameworkElement.LanguageProperty.OverrideMetadata(
            typeof(FrameworkElement),
            new FrameworkPropertyMetadata(XmlLanguage.GetLanguage("es-DO")));

        DispatcherUnhandledException += AlOcurrirExcepcionNoControlada;
    }

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        _proveedor = ConstruirProveedor();

        try
        {
            await _proveedor.GetRequiredService<IInicializadorBaseDatos>().InicializarAsync();
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"No se pudo preparar la base de datos. La aplicación se cerrará.\n\nDetalle: {ex.Message}",
                "ServiTec Caribe",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
            Shutdown(1);
            return;
        }

        var ventana = _proveedor.GetRequiredService<VentanaPrincipal>();
        MainWindow = ventana;
        ventana.Show();

        await ventana.ViewModel.InicializarAsync();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _proveedor?.Dispose();
        base.OnExit(e);
    }

    private static ServiceProvider ConstruirProveedor()
    {
        var carpeta = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ServiTec");
        Directory.CreateDirectory(carpeta);

        var servicios = new ServiceCollection();
        servicios.AddServiTec(new ServiTecOpciones
        {
            CadenaConexion = $"Data Source={Path.Combine(carpeta, "servitec.db")}",
            RutaRegistroNotificaciones = Path.Combine(carpeta, "notificaciones.log"),
        });

        servicios.AddTransient<OrdenesViewModel>();
        servicios.AddTransient<EquiposPorHotelViewModel>();
        servicios.AddTransient<ReportesViewModel>();
        servicios.AddTransient<MainViewModel>();
        servicios.AddTransient<VentanaPrincipal>();

        return servicios.BuildServiceProvider();
    }

    private void AlOcurrirExcepcionNoControlada(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        MessageBox.Show(
            $"Ocurrió un error inesperado. Si la aplicación deja de responder, ciérrela y vuelva a abrirla.\n\nDetalle: {e.Exception.Message}",
            "ServiTec Caribe",
            MessageBoxButton.OK,
            MessageBoxImage.Error);
        e.Handled = true;
    }
}
