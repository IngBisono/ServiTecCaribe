namespace ServiTec.Servicios.Contratos;

public interface IEquipoService
{
    Task<IReadOnlyList<HotelDto>> ListarHotelesAsync(CancellationToken ct = default);

    Task<IReadOnlyList<EquipoDto>> ListarPorHotelAsync(int hotelId, CancellationToken ct = default);

    /// <exception cref="ServiTec.Dominio.Comun.ReglaNegocioException">El equipo no es trasladable o ya está en el taller.</exception>
    Task EnviarAlTallerAsync(int equipoId, CancellationToken ct = default);

    Task RetornarDelTallerAsync(int equipoId, CancellationToken ct = default);
}
