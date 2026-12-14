using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using ServiTec.Servicios.Datos;
using ServiTec.Servicios.DependencyInjection;

namespace ServiTec.Pruebas.Servicios;

/// <summary>
/// Cableado real: AddServiTec sobre una base SQLite en memoria compartida. La conexión «ancla» se mantiene
/// abierta para que la base viva mientras cada operación abre y cierra sus propios contextos.
/// </summary>
internal sealed class EntornoServicios : IAsyncDisposable
{
    public static readonly DateTimeOffset AhoraInicial = new(2026, 12, 13, 10, 0, 0, TimeSpan.Zero);

    private readonly SqliteConnection _ancla;

    private EntornoServicios(Action<IServiceCollection>? configurar)
    {
        var cadena = $"Data Source=servitec-{Guid.NewGuid():N};Mode=Memory;Cache=Shared";
        _ancla = new SqliteConnection(cadena);
        _ancla.Open();

        Tiempo = new FakeTimeProvider(AhoraInicial);
        RutaRegistro = Path.Combine(Path.GetTempPath(), $"servitec-pruebas-{Guid.NewGuid():N}", "notificaciones.log");

        var servicios = new ServiceCollection();
        servicios.AddSingleton<TimeProvider>(Tiempo);
        servicios.AddServiTec(new ServiTecOpciones { CadenaConexion = cadena, RutaRegistroNotificaciones = RutaRegistro });
        configurar?.Invoke(servicios);
        Proveedor = servicios.BuildServiceProvider();
    }

    public FakeTimeProvider Tiempo { get; }
    public string RutaRegistro { get; }
    public ServiceProvider Proveedor { get; }

    public T Obtener<T>() where T : notnull => Proveedor.GetRequiredService<T>();

    /// <summary>Crea el entorno con el esquema aplicado por las migraciones reales, sin datos.</summary>
    public static async Task<EntornoServicios> CrearConEsquemaAsync(Action<IServiceCollection>? configurar = null)
    {
        var entorno = new EntornoServicios(configurar);
        await using var contexto = await entorno.Obtener<IDbContextFactory<ServiTecDbContext>>().CreateDbContextAsync();
        await contexto.Database.MigrateAsync();
        return entorno;
    }

    public static EntornoServicios CrearSinEsquema() => new(null);

    public async Task GuardarAsync(Action<ServiTecDbContext> agregar)
    {
        await using var contexto = await Obtener<IDbContextFactory<ServiTecDbContext>>().CreateDbContextAsync();
        agregar(contexto);
        await contexto.SaveChangesAsync();
    }

    public async Task<T> ConsultarAsync<T>(Func<ServiTecDbContext, Task<T>> consulta)
    {
        await using var contexto = await Obtener<IDbContextFactory<ServiTecDbContext>>().CreateDbContextAsync();
        return await consulta(contexto);
    }

    public async ValueTask DisposeAsync()
    {
        await Proveedor.DisposeAsync();
        await _ancla.DisposeAsync();
        var carpeta = Path.GetDirectoryName(RutaRegistro)!;
        if (Directory.Exists(carpeta))
            Directory.Delete(carpeta, recursive: true);
    }
}
