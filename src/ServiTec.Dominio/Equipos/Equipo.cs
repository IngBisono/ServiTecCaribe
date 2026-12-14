using ServiTec.Dominio.Comun;
using ServiTec.Dominio.Hoteles;

namespace ServiTec.Dominio.Equipos;

/// <summary>
/// Base de todos los equipos. Solo contiene lo que TODOS tienen y hacen: datos de identificación y
/// mantenimiento preventivo. Las capacidades que algunos no tienen (traslado, temperatura,
/// certificación) son interfaces aparte, para que ningún subtipo herede una operación que no puede cumplir.
/// </summary>
public abstract class Equipo
{
    protected Equipo() { } // EF Core

    protected Equipo(Hotel hotel, string numeroSerie, string marca, string ubicacion, DateOnly fechaInstalacion, DateOnly hoy)
    {
        ArgumentNullException.ThrowIfNull(hotel);
        Hotel = hotel;
        HotelId = hotel.Id;
        NumeroSerie = Validar.TextoObligatorio(numeroSerie, "El número de serie");
        Marca = Validar.TextoObligatorio(marca, "La marca");
        Ubicacion = Validar.TextoObligatorio(ubicacion, "La ubicación");
        Validar.Que(fechaInstalacion <= hoy, "La fecha de instalación no puede ser futura.");
        FechaInstalacion = fechaInstalacion;
    }

    public int Id { get; private set; }
    public int HotelId { get; private set; }
    public Hotel? Hotel { get; private set; }
    public string NumeroSerie { get; private set; } = string.Empty;
    public string Marca { get; private set; } = string.Empty;
    public string Ubicacion { get; private set; } = string.Empty;
    public DateOnly FechaInstalacion { get; private set; }
    public DateOnly? UltimoMantenimiento { get; private set; }

    /// <summary>Nombre legible del tipo, para mostrar en pantallas y reportes.</summary>
    public abstract string NombreTipo { get; }

    /// <summary>
    /// Template Method: el algoritmo (tomar la última fecha conocida y proyectar la siguiente) es común;
    /// el intervalo lo decide cada subtipo en <see cref="CalcularSiguiente"/>.
    /// </summary>
    public DateOnly ProximoMantenimiento() => CalcularSiguiente(UltimoMantenimiento ?? FechaInstalacion);

    protected abstract DateOnly CalcularSiguiente(DateOnly fechaBase);

    public void RegistrarMantenimiento(DateOnly fecha)
    {
        Validar.Que(fecha >= FechaInstalacion, "El mantenimiento no puede ser anterior a la instalación.");
        Validar.Que(UltimoMantenimiento is null || fecha >= UltimoMantenimiento,
            "El mantenimiento no puede ser anterior al último registrado.");
        UltimoMantenimiento = fecha;
    }
}
