using ServiTec.Dominio.Comun;
using ServiTec.Dominio.Equipos;
using ServiTec.Dominio.Equipos.Capacidades;
using ServiTec.Servicios.Contratos;
using ServiTec.Servicios.Datos;

namespace ServiTec.Servicios.Servicios;

internal sealed class EquipoService(IUnidadTrabajoFactory unidades) : IEquipoService
{
    public async Task<IReadOnlyList<HotelDto>> ListarHotelesAsync(CancellationToken ct = default)
    {
        await using var unidad = unidades.Crear();
        return await unidad.Hoteles.ListarAsync(ct);
    }

    public async Task<IReadOnlyList<EquipoDto>> ListarPorHotelAsync(int hotelId, CancellationToken ct = default)
    {
        await using var unidad = unidades.Crear();
        return await unidad.Equipos.ListarPorHotelAsync(hotelId, ct);
    }

    public Task EnviarAlTallerAsync(int equipoId, CancellationToken ct = default) =>
        CambiarTallerAsync(equipoId, trasladable => trasladable.EnviarAlTaller(), ct);

    public Task RetornarDelTallerAsync(int equipoId, CancellationToken ct = default) =>
        CambiarTallerAsync(equipoId, trasladable => trasladable.RetornarDelTaller(), ct);

    private async Task CambiarTallerAsync(int equipoId, Action<ITrasladable> operacion, CancellationToken ct)
    {
        await using var unidad = unidades.Crear();

        var equipo = await unidad.Equipos.ObtenerConHotelAsync(equipoId, ct)
            ?? throw new ReglaNegocioException("El equipo seleccionado no existe.");
        if (equipo is not ITrasladable trasladable)
            throw new ReglaNegocioException($"{equipo.NombreTipo} {equipo.NumeroSerie} no se puede trasladar al taller.");

        operacion(trasladable);
        await unidad.GuardarAsync(ct);
    }
}
