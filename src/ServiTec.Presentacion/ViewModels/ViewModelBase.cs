using CommunityToolkit.Mvvm.ComponentModel;
using ServiTec.Dominio.Comun;

namespace ServiTec.Presentacion.ViewModels;

public abstract partial class ViewModelBase : ObservableObject
{
    // Contador y no bool: varias operaciones pueden solaparse (p. ej. un filtro que cambia durante una carga).
    private int _operacionesActivas;

    [ObservableProperty]
    private string? _mensajeError;

    public bool EstaOcupado => _operacionesActivas > 0;

    /// <summary>
    /// Ejecuta una operación mostrando el indicador de ocupado y convirtiendo las violaciones de reglas del
    /// negocio en <see cref="MensajeError"/>. Cualquier otra excepción es un fallo real y se deja subir
    /// hasta el manejador global de la aplicación.
    /// </summary>
    protected async Task EjecutarAsync(Func<Task> accion)
    {
        ArgumentNullException.ThrowIfNull(accion);

        _operacionesActivas++;
        OnPropertyChanged(nameof(EstaOcupado));
        MensajeError = null;
        try
        {
            await accion();
        }
        catch (ReglaNegocioException ex)
        {
            MensajeError = ex.Message;
        }
        finally
        {
            _operacionesActivas--;
            OnPropertyChanged(nameof(EstaOcupado));
        }
    }
}
