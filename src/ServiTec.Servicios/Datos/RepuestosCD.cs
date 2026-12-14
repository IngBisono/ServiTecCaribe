using Microsoft.EntityFrameworkCore;
using ServiTec.Dominio.Inventario;
using ServiTec.Servicios.Contratos;

namespace ServiTec.Servicios.Datos;

internal sealed class RepuestosCD(ServiTecDbContext contexto) : IRepuestosCD
{
    public async Task<IReadOnlyList<Repuesto>> ObtenerPorIdsAsync(IReadOnlyCollection<int> ids, CancellationToken ct) =>
        await contexto.Repuestos.Where(r => ids.Contains(r.Id)).ToListAsync(ct);

    public async Task<IReadOnlyList<RepuestoDto>> ListarAsync(CancellationToken ct) =>
        await contexto.Repuestos.AsNoTracking()
            .OrderBy(r => r.Nombre)
            .Select(r => new RepuestoDto(r.Id, r.Codigo, r.Nombre, r.CostoUnitario, r.Stock))
            .ToListAsync(ct);
}
