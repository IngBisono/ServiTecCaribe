using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ServiTec.Dominio.Equipos;
using ServiTec.Dominio.Hoteles;
using ServiTec.Dominio.Inventario;
using ServiTec.Dominio.Ordenes;
using ServiTec.Dominio.Tecnicos;
using ServiTec.Servicios.Contratos;
using ServiTec.Servicios.Eventos;

namespace ServiTec.Pruebas.Servicios;

public class CierreObserverTests
{
    private static readonly DateOnly Hoy = new(2026, 12, 13);

    private sealed class ManejadorQueRegistra(Func<OrdenCerradaEvento, Task>? alRecibir = null) : IManejadorOrdenCerrada
    {
        public List<OrdenCerradaEvento> Recibidos { get; } = [];

        public async Task ManejarAsync(OrdenCerradaEvento evento, CancellationToken ct)
        {
            if (alRecibir is not null)
                await alRecibir(evento);
            Recibidos.Add(evento);
        }
    }

    private sealed class ManejadorQueFalla : IManejadorOrdenCerrada
    {
        public Task ManejarAsync(OrdenCerradaEvento evento, CancellationToken ct) =>
            throw new IOException("El servidor de correo no responde.");
    }

    private static async Task<(int OrdenId, int RepuestoId)> PrepararOrdenEnProcesoAsync(EntornoServicios entorno)
    {
        var hotel = new Hotel("Hotel Uno", "uno@hotel.example", TipoContrato.Premium);
        var aire = new AireAcondicionado(hotel, "AC-1", "Carrier", "Lobby", new DateOnly(2025, 1, 15), Hoy);
        var tecnico = new Tecnico("Ana", Hoy.AddMonths(6));
        var repuesto = new Repuesto("FIL-1", "Filtro", 10.10m, 10);
        await entorno.GuardarAsync(c => c.AddRange(aire, tecnico, repuesto));

        var ordenes = entorno.Obtener<IOrdenService>();
        var id = await ordenes.CrearAsync(new NuevaOrdenDto(aire.Id, TipoOrden.Correctiva, "No enfría"));
        await ordenes.AsignarAsync(id, tecnico.Id);
        await ordenes.IniciarAsync(id);
        return (id, repuesto.Id);
    }

    [Fact]
    public async Task Cerrar_notifica_a_los_manejadores_despues_de_guardar_con_los_datos_del_cierre()
    {
        EstadoOrden? estadoVistoPorElManejador = null;
        EntornoServicios? entorno = null;
        var manejador = new ManejadorQueRegistra(async _ =>
            estadoVistoPorElManejador = await entorno!.ConsultarAsync(c => c.Ordenes.Select(o => o.Estado).SingleAsync()));
        entorno = await EntornoServicios.CrearConEsquemaAsync(s => s.AddSingleton<IManejadorOrdenCerrada>(manejador));
        await using var _ = entorno;
        var (ordenId, repuestoId) = await PrepararOrdenEnProcesoAsync(entorno);

        await entorno.Obtener<IOrdenService>().CerrarAsync(
            new CierreOrdenDto(ordenId, 2m, [new RepuestoCantidadDto(repuestoId, 3)], null));

        Assert.Equal(EstadoOrden.Cerrada, estadoVistoPorElManejador);
        var evento = Assert.Single(manejador.Recibidos);
        Assert.Equal(new OrdenCerradaEvento(
            ordenId, "Hotel Uno", "uno@hotel.example", "Aire acondicionado AC-1",
            new DateTime(2026, 12, 13, 10, 0, 0), 2m, 30.30m), evento);
    }

    [Fact]
    public async Task Si_un_manejador_falla_la_orden_queda_cerrada_y_los_demas_manejadores_se_ejecutan()
    {
        var antes = new ManejadorQueRegistra();
        var despues = new ManejadorQueRegistra();
        await using var entorno = await EntornoServicios.CrearConEsquemaAsync(s =>
        {
            s.AddSingleton<IManejadorOrdenCerrada>(antes);
            s.AddSingleton<IManejadorOrdenCerrada, ManejadorQueFalla>();
            s.AddSingleton<IManejadorOrdenCerrada>(despues);
        });
        var (ordenId, _) = await PrepararOrdenEnProcesoAsync(entorno);

        await entorno.Obtener<IOrdenService>().CerrarAsync(new CierreOrdenDto(ordenId, 1m, [], null));

        Assert.Equal(EstadoOrden.Cerrada, (await entorno.Obtener<IOrdenService>().ListarAsync(null)).Single().Estado);
        Assert.Single(antes.Recibidos);
        Assert.Single(despues.Recibidos);
    }

    [Fact]
    public async Task El_notificador_simulado_escribe_una_linea_legible_en_el_registro()
    {
        await using var entorno = await EntornoServicios.CrearConEsquemaAsync();
        var (ordenId, repuestoId) = await PrepararOrdenEnProcesoAsync(entorno);

        await entorno.Obtener<IOrdenService>().CerrarAsync(
            new CierreOrdenDto(ordenId, 2m, [new RepuestoCantidadDto(repuestoId, 3)], null));

        var lineas = await File.ReadAllLinesAsync(entorno.RutaRegistro);
        var linea = Assert.Single(lineas);
        Assert.Contains("uno@hotel.example", linea);
        Assert.Contains($"orden #{ordenId}", linea);
        Assert.Contains("Aire acondicionado AC-1", linea);
        Assert.Contains("30.30", linea);
    }

    [Fact]
    public async Task Una_orden_que_no_se_puede_cerrar_no_notifica_a_nadie()
    {
        var manejador = new ManejadorQueRegistra();
        await using var entorno = await EntornoServicios.CrearConEsquemaAsync(s => s.AddSingleton<IManejadorOrdenCerrada>(manejador));
        var (ordenId, repuestoId) = await PrepararOrdenEnProcesoAsync(entorno);

        await Assert.ThrowsAnyAsync<Exception>(() => entorno.Obtener<IOrdenService>().CerrarAsync(
            new CierreOrdenDto(ordenId, 1m, [new RepuestoCantidadDto(repuestoId, 11)], null)));

        Assert.Empty(manejador.Recibidos);
    }
}
