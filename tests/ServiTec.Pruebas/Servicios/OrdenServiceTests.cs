using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ServiTec.Dominio.Comun;
using ServiTec.Dominio.Equipos;
using ServiTec.Dominio.Hoteles;
using ServiTec.Dominio.Inventario;
using ServiTec.Dominio.Ordenes;
using ServiTec.Dominio.Tecnicos;
using ServiTec.Servicios.Contratos;

namespace ServiTec.Pruebas.Servicios;

public class OrdenServiceTests : IAsyncLifetime
{
    private static readonly DateOnly Hoy = new(2026, 12, 13);

    private EntornoServicios _entorno = null!;
    private AireAcondicionado _aire = null!;
    private Ascensor _ascensor = null!;
    private Caldera _calderaBasico = null!;
    private CamaraFrigorifica _camara = null!;
    private Tecnico _certificada = null!;
    private Tecnico _sinCertificacion = null!;
    private Repuesto _filtro = null!;

    private IOrdenService Ordenes => _entorno.Obtener<IOrdenService>();

    public async Task InitializeAsync()
    {
        _entorno = await EntornoServicios.CrearConEsquemaAsync();
        var premium = new Hotel("Hotel Premium", "premium@hotel.example", TipoContrato.Premium);
        var basico = new Hotel("Hotel Básico", "basico@hotel.example", TipoContrato.Basico);
        var instalacion = new DateOnly(2025, 1, 15);
        _aire = new AireAcondicionado(premium, "AC-1", "Carrier", "Lobby", instalacion, Hoy);
        _ascensor = new Ascensor(premium, "AS-1", "Otis", "Torre A", instalacion, Hoy);
        _calderaBasico = new Caldera(basico, "CA-1", "Bosch", "Sótano", instalacion, Hoy);
        _camara = new CamaraFrigorifica(premium, "CF-1", "Daikin", "Cocina", instalacion, Hoy, -22m, -18m);
        _certificada = new Tecnico("Ana", Hoy.AddMonths(6));
        _sinCertificacion = new Tecnico("Luis");
        _filtro = new Repuesto("FIL-1", "Filtro", 10.10m, 10);

        await _entorno.GuardarAsync(c =>
        {
            c.AddRange(_aire, _ascensor, _calderaBasico, _camara, _certificada, _sinCertificacion, _filtro);
        });
    }

    public async Task DisposeAsync() => await _entorno.DisposeAsync();

    [Fact]
    public async Task Crear_calcula_la_prioridad_segun_equipo_y_contrato_y_la_fecha_limite_segun_el_SLA()
    {
        var idAscensor = await Ordenes.CrearAsync(new NuevaOrdenDto(_ascensor.Id, TipoOrden.Correctiva, "Se detiene"));
        var idCaldera = await Ordenes.CrearAsync(new NuevaOrdenDto(_calderaBasico.Id, TipoOrden.Preventiva, "Revisión"));

        var lista = await Ordenes.ListarAsync(null);

        var ascensor = lista.Single(o => o.Id == idAscensor);
        Assert.Equal(Prioridad.Alta, ascensor.Prioridad);
        Assert.Equal(EstadoOrden.Abierta, ascensor.Estado);
        Assert.Equal(new DateTime(2026, 12, 13, 10, 0, 0), ascensor.FechaCreacion);
        Assert.Equal(new DateTime(2026, 12, 14, 10, 0, 0), ascensor.FechaLimite);
        Assert.Equal("Hotel Premium", ascensor.Hotel);
        Assert.Equal("Ascensor AS-1", ascensor.Equipo);
        Assert.Null(ascensor.Tecnico);

        var caldera = lista.Single(o => o.Id == idCaldera);
        Assert.Equal(Prioridad.Baja, caldera.Prioridad);
        Assert.Equal(new DateTime(2026, 12, 20, 10, 0, 0), caldera.FechaLimite);
    }

    [Fact]
    public async Task Crear_con_un_equipo_inexistente_es_un_error_de_negocio()
    {
        var error = await Assert.ThrowsAsync<ReglaNegocioException>(() =>
            Ordenes.CrearAsync(new NuevaOrdenDto(9999, TipoOrden.Correctiva, "x")));

        Assert.Contains("equipo", error.Message);
    }

    [Fact]
    public async Task Asignar_un_ascensor_a_un_tecnico_sin_certificacion_falla_y_no_cambia_la_orden()
    {
        var id = await Ordenes.CrearAsync(new NuevaOrdenDto(_ascensor.Id, TipoOrden.Correctiva, "Se detiene"));

        await Assert.ThrowsAsync<ReglaNegocioException>(() => Ordenes.AsignarAsync(id, _sinCertificacion.Id));

        var orden = (await Ordenes.ListarAsync(null)).Single(o => o.Id == id);
        Assert.Equal(EstadoOrden.Abierta, orden.Estado);
        Assert.Null(orden.Tecnico);
    }

    [Fact]
    public async Task Un_tecnico_sin_certificacion_si_puede_atender_equipos_que_no_la_exigen()
    {
        var id = await Ordenes.CrearAsync(new NuevaOrdenDto(_aire.Id, TipoOrden.Correctiva, "No enfría"));

        await Ordenes.AsignarAsync(id, _sinCertificacion.Id);

        var orden = (await Ordenes.ListarAsync(EstadoOrden.Asignada)).Single();
        Assert.Equal("Luis", orden.Tecnico);
    }

    [Fact]
    public async Task Operar_sobre_una_orden_o_tecnico_inexistente_es_un_error_de_negocio()
    {
        var id = await Ordenes.CrearAsync(new NuevaOrdenDto(_aire.Id, TipoOrden.Correctiva, "No enfría"));

        await Assert.ThrowsAsync<ReglaNegocioException>(() => Ordenes.AsignarAsync(9999, _certificada.Id));
        await Assert.ThrowsAsync<ReglaNegocioException>(() => Ordenes.AsignarAsync(id, 9999));
        await Assert.ThrowsAsync<ReglaNegocioException>(() => Ordenes.IniciarAsync(9999));
        await Assert.ThrowsAsync<ReglaNegocioException>(() =>
            Ordenes.CerrarAsync(new CierreOrdenDto(9999, 1m, [], null)));
    }

    [Fact]
    public async Task Flujo_completo_persiste_estado_horas_stock_descontado_y_costo_unitario_congelado()
    {
        var id = await Ordenes.CrearAsync(new NuevaOrdenDto(_aire.Id, TipoOrden.Correctiva, "No enfría"));
        await Ordenes.AsignarAsync(id, _certificada.Id);
        await Ordenes.IniciarAsync(id);
        _entorno.Tiempo.Advance(TimeSpan.FromHours(3));

        await Ordenes.CerrarAsync(new CierreOrdenDto(id, 2.5m, [new RepuestoCantidadDto(_filtro.Id, 3)], null));

        // Un cambio de precio posterior no debe alterar el costo histórico.
        await _entorno.ConsultarAsync(c => c.Database.ExecuteSqlRawAsync("UPDATE Repuestos SET CostoUnitario = '99.00'"));

        var orden = await _entorno.ConsultarAsync(c => c.Ordenes.Include(o => o.RepuestosUsados).SingleAsync(o => o.Id == id));
        Assert.Equal(EstadoOrden.Cerrada, orden.Estado);
        Assert.Equal(2.5m, orden.HorasTrabajadas);
        Assert.Equal(new DateTime(2026, 12, 13, 13, 0, 0), orden.FechaCierre);
        var uso = Assert.Single(orden.RepuestosUsados);
        Assert.Equal(3, uso.Cantidad);
        Assert.Equal(10.10m, uso.CostoUnitario);

        var repuestos = await _entorno.Obtener<ICatalogoService>().ListarRepuestosAsync();
        Assert.Equal(7, repuestos.Single().Stock);
    }

    [Fact]
    public async Task Cerrar_una_camara_exige_temperatura_y_el_stock_insuficiente_no_cierra_la_orden()
    {
        var id = await Ordenes.CrearAsync(new NuevaOrdenDto(_camara.Id, TipoOrden.Correctiva, "Alarma"));
        await Ordenes.AsignarAsync(id, _certificada.Id);
        await Ordenes.IniciarAsync(id);

        await Assert.ThrowsAsync<ReglaNegocioException>(() => Ordenes.CerrarAsync(new CierreOrdenDto(id, 1m, [], null)));
        await Assert.ThrowsAsync<ReglaNegocioException>(() =>
            Ordenes.CerrarAsync(new CierreOrdenDto(id, 1m, [new RepuestoCantidadDto(_filtro.Id, 11)], -20m)));
        await Assert.ThrowsAsync<ReglaNegocioException>(() =>
            Ordenes.CerrarAsync(new CierreOrdenDto(id, 1m, [new RepuestoCantidadDto(9999, 1)], -20m)));

        var orden = (await Ordenes.ListarAsync(null)).Single();
        Assert.Equal(EstadoOrden.EnProceso, orden.Estado);
        Assert.True(orden.RegistraTemperatura);
        Assert.Equal(10, (await _entorno.Obtener<ICatalogoService>().ListarRepuestosAsync()).Single().Stock);

        await Ordenes.CerrarAsync(new CierreOrdenDto(id, 1m, [], -20m));
        Assert.Equal(EstadoOrden.Cerrada, (await Ordenes.ListarAsync(null)).Single().Estado);
    }

    [Fact]
    public async Task Listar_filtra_por_estado_y_marca_las_vencidas()
    {
        var id = await Ordenes.CrearAsync(new NuevaOrdenDto(_ascensor.Id, TipoOrden.Correctiva, "Se detiene"));
        Assert.False((await Ordenes.ListarAsync(EstadoOrden.Abierta)).Single().Vencida);

        _entorno.Tiempo.Advance(TimeSpan.FromHours(25));

        var abiertas = await Ordenes.ListarAsync(EstadoOrden.Abierta);
        Assert.Equal(id, abiertas.Single().Id);
        Assert.True(abiertas.Single().Vencida);
        Assert.Empty(await Ordenes.ListarAsync(EstadoOrden.Cerrada));
    }
}
