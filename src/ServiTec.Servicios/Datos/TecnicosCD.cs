using Microsoft.EntityFrameworkCore;
using ServiTec.Dominio.Tecnicos;
using ServiTec.Servicios.Contratos;

namespace ServiTec.Servicios.Datos;

internal sealed class TecnicosCD(ServiTecDbContext contexto) : ITecnicosCD
{
    public Task<Tecnico?> ObtenerAsync(int id, CancellationToken ct) =>
        contexto.Tecnicos.FirstOrDefaultAsync(t => t.Id == id, ct);

    public async Task<IReadOnlyList<TecnicoDto>> ListarAsync(DateOnly hoy, CancellationToken ct) =>
        await contexto.Tecnicos.AsNoTracking()
            .OrderBy(t => t.Nombre)
            .Select(t => new TecnicoDto(
                t.Id, t.Nombre, t.CertificacionVenceEl,
                t.CertificacionVenceEl != null && t.CertificacionVenceEl >= hoy))
            .ToListAsync(ct);
}
