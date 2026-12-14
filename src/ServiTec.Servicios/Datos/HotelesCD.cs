using Microsoft.EntityFrameworkCore;
using ServiTec.Servicios.Contratos;

namespace ServiTec.Servicios.Datos;

internal sealed class HotelesCD(ServiTecDbContext contexto) : IHotelesCD
{
    public async Task<IReadOnlyList<HotelDto>> ListarAsync(CancellationToken ct) =>
        await contexto.Hoteles.AsNoTracking()
            .OrderBy(h => h.Nombre)
            .Select(h => new HotelDto(h.Id, h.Nombre, h.TipoContrato))
            .ToListAsync(ct);
}
