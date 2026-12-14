using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using ServiTec.Dominio.Prioridades;
using ServiTec.Servicios.Contratos;
using ServiTec.Servicios.Datos;
using ServiTec.Servicios.Eventos;
using ServiTec.Servicios.Servicios;

namespace ServiTec.Servicios.DependencyInjection;

public static class ServiTecServiceCollectionExtensions
{
    /// <summary>Raíz de composición de la capa de servicios: lo único que la aplicación necesita invocar.</summary>
    public static IServiceCollection AddServiTec(this IServiceCollection services, ServiTecOpciones opciones)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(opciones);

        services.TryAddSingleton(TimeProvider.System);

        // La fábrica es singleton, pero cada contexto que crea es de vida corta y nunca se comparte.
        services.AddDbContextFactory<ServiTecDbContext>(o => o.UseSqlite(opciones.CadenaConexion));
        services.AddSingleton<IUnidadTrabajoFactory, UnidadTrabajoFactory>();

        // Las clases *CD ligadas a una operación las crea la UnidadTrabajo con su contexto; estas dos no
        // necesitan unidad de trabajo porque abren su propio contexto de solo lectura.
        services.AddTransient<IReportesCD, ReportesCD>();
        services.AddTransient<IReportesAdoCD, ReportesAdoCD>();

        // Los servicios no guardan estado entre llamadas: Transient evita ataduras a un ámbito (la aplicación de escritorio no usa ámbitos).
        services.AddTransient<IOrdenService, OrdenService>();
        services.AddTransient<IEquipoService, EquipoService>();
        services.AddTransient<ICatalogoService, CatalogoService>();
        services.AddTransient<IReporteService, ReporteService>();

        services.AddSingleton(new CalculadoraPrioridad(ReglasPrioridadIniciales.Crear()));

        services.AddSingleton<IManejadorOrdenCerrada>(new NotificadorHotelSimulado(opciones.RutaRegistroNotificaciones));

        services.AddTransient<IInicializadorBaseDatos, InicializadorBaseDatos>();
        return services;
    }
}
