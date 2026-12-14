using ServiTec.Dominio.Comun;
using ServiTec.Dominio.Ordenes;
using ServiTec.Servicios.Contratos;

namespace ServiTec.Pruebas.Servicios;

public class ReporteServiceTests : IAsyncLifetime
{
    private EntornoServicios _entorno = null!;
    private IReporteService Reportes => _entorno.Obtener<IReporteService>();

    public async Task InitializeAsync()
    {
        _entorno = await EntornoServicios.CrearConEsquemaAsync();
        await EscenarioReportes.CargarAsync(_entorno);
    }

    public async Task DisposeAsync() => await _entorno.DisposeAsync();

    [Fact]
    public async Task Horas_por_tecnico_suma_solo_las_cerradas_en_el_periodo_y_ordena_de_mayor_a_menor()
    {
        var resultado = await Reportes.HorasPorTecnicoAsync(EscenarioReportes.Anio, EscenarioReportes.Mes);

        Assert.Equal(
            [new HorasPorTecnicoDto("Luis", 5m), new HorasPorTecnicoDto("Ana", 4.5m)],
            resultado);
    }

    [Fact]
    public async Task Equipos_con_mas_fallas_cuenta_correctivas_creadas_en_el_periodo_y_desempata_por_equipo()
    {
        var resultado = await Reportes.EquiposConMasFallasAsync(EscenarioReportes.Anio, EscenarioReportes.Mes);

        Assert.Equal(3, resultado.Count);
        Assert.Equal(new EquipoConFallasDto(resultado[0].EquipoId, "Hotel Uno", "Aire acondicionado AC-1", 3), resultado[0]);
        // Empate a 2 fallas: manda el menor identificador de equipo, para que el top 10 sea estable.
        Assert.True(resultado[1].EquipoId < resultado[2].EquipoId);
        Assert.Equal(["Aire acondicionado AC-2", "Caldera CA-1"], resultado.Skip(1).Select(f => f.Equipo).Order());
        Assert.All(resultado.Skip(1), f => Assert.Equal(2, f.Fallas));
    }

    [Fact]
    public async Task Costo_de_repuestos_por_hotel_suma_cantidad_por_costo_unitario_de_las_cerradas_en_el_periodo()
    {
        var resultado = await Reportes.CostoRepuestosPorHotelAsync(EscenarioReportes.Anio, EscenarioReportes.Mes);

        // Hotel Uno: 3×10.10 + 10×0.35 + 1×10.10 (caldera) + 1×10.10 (cerrada 0:00 del 1 nov) = 54.00; Hotel Dos: 2×10.10 = 20.20.
        Assert.Equal(
            [new CostoRepuestosHotelDto("Hotel Uno", 54.00m), new CostoRepuestosHotelDto("Hotel Dos", 20.20m)],
            resultado);
    }

    [Fact]
    public async Task Costo_de_repuestos_con_ADO_NET_devuelve_lo_mismo_que_con_EF_Core()
    {
        var ef = await Reportes.CostoRepuestosPorHotelAsync(EscenarioReportes.Anio, EscenarioReportes.Mes);
        var ado = await Reportes.CostoRepuestosPorHotelAdoAsync(EscenarioReportes.Anio, EscenarioReportes.Mes);

        Assert.NotEmpty(ado);
        Assert.Equal(ef, ado);
    }

    [Fact]
    public async Task Ordenes_vencidas_son_las_no_cerradas_con_plazo_cumplido_ordenadas_por_mayor_atraso()
    {
        var resultado = await Reportes.OrdenesVencidasAsync();

        Assert.Collection(resultado,
            primera =>
            {
                Assert.Equal("Hotel Dos", primera.Hotel);
                Assert.Equal("Aire acondicionado AC-2", primera.Equipo);
                Assert.Equal(Prioridad.Baja, primera.Prioridad);
                Assert.Equal(new DateTime(2026, 11, 19, 10, 0, 0), primera.FechaLimite);
                Assert.Equal(24 * 24, primera.HorasDeAtraso, precision: 6);
            },
            segunda =>
            {
                Assert.Equal("Hotel Uno", segunda.Hotel);
                Assert.Equal(Prioridad.Alta, segunda.Prioridad);
                Assert.Equal(17 * 24 + 2, segunda.HorasDeAtraso, precision: 6);
            });
    }

    [Fact]
    public async Task Ordenes_vencidas_deja_de_incluir_las_que_aun_estan_dentro_de_plazo_y_suma_las_nuevas_al_avanzar_el_reloj()
    {
        _entorno.Tiempo.Advance(TimeSpan.FromDays(2));

        var resultado = await Reportes.OrdenesVencidasAsync();

        Assert.Equal(3, resultado.Count);
    }

    [Theory]
    [InlineData(2026, 0)]
    [InlineData(2026, 13)]
    [InlineData(0, 5)]
    public async Task Un_periodo_invalido_es_un_error_de_negocio(int anio, int mes)
    {
        await Assert.ThrowsAsync<ReglaNegocioException>(() => Reportes.HorasPorTecnicoAsync(anio, mes));
        await Assert.ThrowsAsync<ReglaNegocioException>(() => Reportes.CostoRepuestosPorHotelAdoAsync(anio, mes));
    }
}
