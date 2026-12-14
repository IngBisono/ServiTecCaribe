using Microsoft.EntityFrameworkCore;
using ServiTec.Dominio.Equipos;
using ServiTec.Dominio.Equipos.Capacidades;
using ServiTec.Servicios.Contratos;

namespace ServiTec.Servicios.Datos;

internal sealed class EquiposCD(ServiTecDbContext contexto) : IEquiposCD
{
    public Task<Equipo?> ObtenerConHotelAsync(int id, CancellationToken ct) =>
        contexto.Equipos.Include(e => e.Hotel).FirstOrDefaultAsync(e => e.Id == id, ct);

    public async Task<IReadOnlyList<EquipoDto>> ListarPorHotelAsync(int hotelId, CancellationToken ct)
    {
        // ProximoMantenimiento y NombreTipo son lógica de dominio que SQL no puede evaluar: se filtra en la
        // base por hotel y se mapea en memoria. Es un conjunto pequeño (los equipos de un solo hotel).
        var equipos = await contexto.Equipos.AsNoTracking()
            .Where(e => e.HotelId == hotelId)
            .OrderBy(e => e.NumeroSerie)
            .ToListAsync(ct);

        return equipos
            .Select(e => new EquipoDto(
                e.Id, e.HotelId, e.NombreTipo, e.NumeroSerie, e.Marca, e.Ubicacion, e.FechaInstalacion,
                e.UltimoMantenimiento, e.ProximoMantenimiento(),
                EsTrasladable: e is ITrasladable,
                EnTaller: e is ITrasladable { EnTaller: true },
                RequiereCertificacion: e is IRequiereCertificacion,
                RegistraTemperatura: e is IRegistraTemperatura))
            .ToList();
    }
}
