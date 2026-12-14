using ServiTec.Servicios.Contratos;
using ServiTec.Servicios.Datos;

namespace ServiTec.Servicios.Servicios;

internal sealed class CatalogoService(IUnidadTrabajoFactory unidades, TimeProvider tiempo) : ICatalogoService
{
    public async Task<IReadOnlyList<TecnicoDto>> ListarTecnicosAsync(CancellationToken ct = default)
    {
        await using var unidad = unidades.Crear();
        return await unidad.Tecnicos.ListarAsync(DateOnly.FromDateTime(tiempo.GetLocalNow().DateTime), ct);
    }

    public async Task<IReadOnlyList<RepuestoDto>> ListarRepuestosAsync(CancellationToken ct = default)
    {
        await using var unidad = unidades.Crear();
        return await unidad.Repuestos.ListarAsync(ct);
    }
}
