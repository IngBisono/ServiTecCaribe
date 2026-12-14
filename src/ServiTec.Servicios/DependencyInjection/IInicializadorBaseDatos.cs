namespace ServiTec.Servicios.DependencyInjection;

public interface IInicializadorBaseDatos
{
    /// <summary>Aplica las migraciones pendientes y, si la base está vacía, carga los datos de ejemplo.</summary>
    Task InicializarAsync(CancellationToken ct = default);
}
