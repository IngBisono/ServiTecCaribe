using System.Globalization;

namespace ServiTec.Servicios.Eventos;

/// <summary>Simula el correo al hotel: agrega una línea legible al archivo de registro configurado.</summary>
internal sealed class NotificadorHotelSimulado(string rutaRegistro) : IManejadorOrdenCerrada
{
    // Instancia única registrada en DI: varios cierres simultáneos no deben intercalar escrituras.
    private readonly SemaphoreSlim _escritura = new(1, 1);

    public async Task ManejarAsync(OrdenCerradaEvento evento, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(evento);
        var linea = string.Create(CultureInfo.InvariantCulture,
            $"{evento.FechaCierre:yyyy-MM-dd HH:mm} | Para: {evento.EmailHotel} | Hotel {evento.Hotel}: la orden #{evento.OrdenId} " +
            $"del equipo {evento.Equipo} fue cerrada. Horas trabajadas: {evento.HorasTrabajadas:0.##}; " +
            $"costo de repuestos: {evento.CostoRepuestos:0.00}.{Environment.NewLine}");

        await _escritura.WaitAsync(ct);
        try
        {
            var carpeta = Path.GetDirectoryName(Path.GetFullPath(rutaRegistro));
            if (!string.IsNullOrEmpty(carpeta))
                Directory.CreateDirectory(carpeta);
            await File.AppendAllTextAsync(rutaRegistro, linea, ct);
        }
        finally
        {
            _escritura.Release();
        }
    }
}
