using ServiTec.Dominio.Comun;
using ServiTec.Dominio.Ordenes;

namespace ServiTec.Pruebas.Dominio;

public class OrdenTrabajoTests
{
    [Fact]
    public void Una_orden_nueva_esta_abierta_y_su_limite_sale_del_sla()
    {
        var orden = Fabrica.Orden(Fabrica.Aire(), prioridad: Prioridad.Critica);

        Assert.Equal(EstadoOrden.Abierta, orden.Estado);
        Assert.Equal(Fabrica.Ahora.AddHours(4), orden.FechaLimite);
    }

    [Fact]
    public void Recorre_los_cuatro_estados_en_orden()
    {
        var orden = Fabrica.Orden(Fabrica.Aire());

        orden.Asignar(Fabrica.TecnicoSinCertificacion(), Fabrica.Hoy);
        Assert.Equal(EstadoOrden.Asignada, orden.Estado);

        orden.Iniciar();
        Assert.Equal(EstadoOrden.EnProceso, orden.Estado);

        orden.Cerrar(2m, [], null, Fabrica.Ahora.AddHours(3));
        Assert.Equal(EstadoOrden.Cerrada, orden.Estado);
        Assert.Equal(2m, orden.HorasTrabajadas);
    }

    [Fact]
    public void No_se_puede_iniciar_sin_asignar() =>
        Assert.Throws<ReglaNegocioException>(Fabrica.Orden(Fabrica.Aire()).Iniciar);

    [Fact]
    public void No_se_puede_cerrar_sin_iniciar()
    {
        var orden = Fabrica.Orden(Fabrica.Aire());
        orden.Asignar(Fabrica.TecnicoCertificado(), Fabrica.Hoy);

        Assert.Throws<ReglaNegocioException>(() => orden.Cerrar(1m, [], null, Fabrica.Ahora));
    }

    [Fact]
    public void Ascensores_y_calderas_exigen_tecnico_con_certificacion_vigente()
    {
        var vencido = new ServiTec.Dominio.Tecnicos.Tecnico("Pedro", Fabrica.Hoy.AddDays(-1));

        Assert.Throws<ReglaNegocioException>(() => Fabrica.Orden(Fabrica.Ascensor()).Asignar(Fabrica.TecnicoSinCertificacion(), Fabrica.Hoy));
        Assert.Throws<ReglaNegocioException>(() => Fabrica.Orden(Fabrica.Caldera()).Asignar(vencido, Fabrica.Hoy));

        var orden = Fabrica.Orden(Fabrica.Caldera());
        orden.Asignar(Fabrica.TecnicoCertificado(), Fabrica.Hoy);
        Assert.Equal(EstadoOrden.Asignada, orden.Estado);
    }

    [Fact]
    public void La_camara_frigorifica_exige_temperatura_al_cerrar()
    {
        var orden = Fabrica.OrdenEnProceso(Fabrica.Camara());

        Assert.Throws<ReglaNegocioException>(() => orden.Cerrar(1m, [], null, Fabrica.Ahora));

        orden.Cerrar(1m, [], -19.5m, Fabrica.Ahora);
        Assert.Equal(-19.5m, orden.TemperaturaRegistrada);
    }

    [Fact]
    public void Un_equipo_sin_registro_de_temperatura_no_acepta_temperatura() =>
        Assert.Throws<ReglaNegocioException>(() => Fabrica.OrdenEnProceso(Fabrica.Aire()).Cerrar(1m, [], 20m, Fabrica.Ahora));

    [Fact]
    public void Las_horas_trabajadas_deben_ser_positivas() =>
        Assert.Throws<ReglaNegocioException>(() => Fabrica.OrdenEnProceso(Fabrica.Aire()).Cerrar(0m, [], null, Fabrica.Ahora));

    [Fact]
    public void Cerrar_descuenta_inventario_y_congela_el_costo_unitario()
    {
        var filtro = Fabrica.Repuesto(stock: 10, costo: 25m);
        var orden = Fabrica.OrdenEnProceso(Fabrica.Aire());

        orden.Cerrar(1.5m, [new LineaRepuesto(filtro, 3)], null, Fabrica.Ahora);

        Assert.Equal(7, filtro.Stock);
        var usado = Assert.Single(orden.RepuestosUsados);
        Assert.Equal(3, usado.Cantidad);
        Assert.Equal(75m, usado.Costo);
    }

    [Fact]
    public void Con_stock_insuficiente_no_se_descuenta_nada()
    {
        var filtro = Fabrica.Repuesto(stock: 10);
        var correa = new ServiTec.Dominio.Inventario.Repuesto("COR-01", "Correa", 12m, 1);
        var orden = Fabrica.OrdenEnProceso(Fabrica.Aire());

        Assert.Throws<ReglaNegocioException>(() =>
            orden.Cerrar(1m, [new LineaRepuesto(filtro, 2), new LineaRepuesto(correa, 5)], null, Fabrica.Ahora));

        Assert.Equal(10, filtro.Stock);
        Assert.Equal(1, correa.Stock);
        Assert.Equal(EstadoOrden.EnProceso, orden.Estado);
    }

    [Fact]
    public void Cerrar_una_preventiva_actualiza_el_mantenimiento_del_equipo()
    {
        var aire = Fabrica.Aire();
        var orden = Fabrica.OrdenEnProceso(aire, TipoOrden.Preventiva);

        orden.Cerrar(1m, [], null, Fabrica.Ahora);

        Assert.Equal(Fabrica.Hoy, aire.UltimoMantenimiento);
    }

    [Fact]
    public void Cerrar_una_correctiva_no_cuenta_como_mantenimiento()
    {
        var aire = Fabrica.Aire();

        Fabrica.OrdenEnProceso(aire).Cerrar(1m, [], null, Fabrica.Ahora);

        Assert.Null(aire.UltimoMantenimiento);
    }

    [Fact]
    public void Vencida_es_no_cerrada_y_pasada_de_su_limite()
    {
        var orden = Fabrica.Orden(Fabrica.Aire(), prioridad: Prioridad.Alta);

        Assert.False(orden.EstaVencida(Fabrica.Ahora.AddHours(23)));
        Assert.True(orden.EstaVencida(Fabrica.Ahora.AddHours(25)));
    }
}
