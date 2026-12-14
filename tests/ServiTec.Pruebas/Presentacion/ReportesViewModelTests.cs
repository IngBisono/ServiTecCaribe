using ServiTec.Dominio.Comun;
using ServiTec.Dominio.Ordenes;
using ServiTec.Presentacion.ViewModels;
using ServiTec.Servicios.Contratos;
using Microsoft.Extensions.Time.Testing;

namespace ServiTec.Pruebas.Presentacion;

public class ReportesViewModelTests
{
    private readonly ReporteServiceFalso _reportes = new();
    private readonly FakeTimeProvider _tiempo = new(new DateTimeOffset(2026, 12, 13, 10, 0, 0, TimeSpan.Zero));

    private ReportesViewModel Crear() => new(_reportes, _tiempo);

    [Fact]
    public void El_mes_y_el_anio_por_defecto_salen_del_TimeProvider()
    {
        var vm = Crear();

        Assert.Equal(2026, vm.Anio);
        Assert.Equal(12, vm.Mes);
    }

    [Fact]
    public void Los_anios_van_de_cinco_atras_hasta_el_actual_y_los_meses_son_los_doce()
    {
        var vm = Crear();

        Assert.Equal([2021, 2022, 2023, 2024, 2025, 2026], vm.Anios);
        Assert.Equal(12, vm.Meses.Count);
        Assert.Equal(new OpcionMes(1, "Enero"), vm.Meses.First());
        Assert.Equal(new OpcionMes(12, "Diciembre"), vm.Meses.Last());
    }

    [Fact]
    public async Task Generar_llena_todas_las_colecciones_incluida_la_de_ADO()
    {
        _reportes.HorasPorTecnico.Add(new HorasPorTecnicoDto("Ana", 6.5m));
        _reportes.EquiposConMasFallas.Add(new EquipoConFallasDto(1, "Hotel Uno", "AC-001", 4));
        _reportes.CostoRepuestos.Add(new CostoRepuestosHotelDto("Hotel Uno", 150m));
        _reportes.CostoRepuestosAdo.Add(new CostoRepuestosHotelDto("Hotel Uno", 149.5m));
        _reportes.OrdenesVencidas.Add(new OrdenVencidaDto(7, "Hotel Uno", "AC-001", Prioridad.Alta, new DateTime(2026, 11, 30, 16, 0, 0), 12.5));
        var vm = Crear();
        vm.Anio = 2026;
        vm.Mes = 11;

        await vm.GenerarCommand.ExecuteAsync(null);

        Assert.Equal(new HorasPorTecnicoDto("Ana", 6.5m), Assert.Single(vm.HorasPorTecnico));
        Assert.Equal(4, Assert.Single(vm.EquiposConMasFallas).Fallas);
        Assert.Equal(150m, Assert.Single(vm.CostoRepuestos).Costo);
        Assert.Equal(149.5m, Assert.Single(vm.CostoRepuestosAdo).Costo);
        Assert.Equal(7, Assert.Single(vm.OrdenesVencidas).OrdenId);
    }

    [Fact]
    public async Task Generar_consulta_todos_los_reportes_del_mes_elegido()
    {
        var vm = Crear();
        vm.Anio = 2026;
        vm.Mes = 11;

        await vm.GenerarCommand.ExecuteAsync(null);

        Assert.Equal(4, _reportes.PeriodosConsultados.Count);
        Assert.All(_reportes.PeriodosConsultados, periodo => Assert.Equal((2026, 11), periodo));
    }

    [Fact]
    public async Task Regla_de_negocio_al_generar_se_muestra_en_MensajeError_y_no_deja_ocupado()
    {
        _reportes.ErrorAlGenerar = new ReglaNegocioException("El período no es válido.");
        var vm = Crear();

        await vm.GenerarCommand.ExecuteAsync(null);

        Assert.Equal("El período no es válido.", vm.MensajeError);
        Assert.False(vm.EstaOcupado);
    }
}
