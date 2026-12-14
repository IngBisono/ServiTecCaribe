namespace ServiTec.Servicios.Contratos;

public interface ICatalogoService
{
    Task<IReadOnlyList<TecnicoDto>> ListarTecnicosAsync(CancellationToken ct = default);

    Task<IReadOnlyList<RepuestoDto>> ListarRepuestosAsync(CancellationToken ct = default);
}
