using Microsoft.EntityFrameworkCore;
using ServiTec.Dominio.Equipos;
using ServiTec.Dominio.Ordenes;
using ServiTec.Servicios.Contratos;
using ServiTec.Servicios.DependencyInjection;

namespace ServiTec.Pruebas.Servicios;

public class InicializadorBaseDatosTests
{
    private static async Task<(int Hoteles, int Equipos, int Tecnicos, int Repuestos, int Ordenes)> ContarAsync(EntornoServicios entorno) =>
        await entorno.ConsultarAsync(async c => (
            await c.Hoteles.CountAsync(), await c.Equipos.CountAsync(), await c.Tecnicos.CountAsync(),
            await c.Repuestos.CountAsync(), await c.Ordenes.CountAsync()));

    [Fact]
    public async Task Crea_la_base_con_migraciones_y_la_siembra()
    {
        await using var entorno = EntornoServicios.CrearSinEsquema();

        await entorno.Obtener<IInicializadorBaseDatos>().InicializarAsync();

        var (hoteles, equipos, tecnicos, repuestos, ordenes) = await ContarAsync(entorno);
        Assert.Equal(3, hoteles);
        Assert.Equal(15, equipos);
        Assert.Equal(4, tecnicos);
        Assert.Equal(8, repuestos);
        Assert.InRange(ordenes, 28, 32);

        var tiposDeEquipo = await entorno.ConsultarAsync(c => c.Equipos.Select(e => EF.Property<string>(e, "TipoEquipo")).Distinct().ToListAsync());
        Assert.Equal(
            [nameof(AireAcondicionado), nameof(Ascensor), nameof(Caldera), nameof(CamaraFrigorifica), nameof(PlantaElectrica)],
            tiposDeEquipo.Order());
    }

    [Fact]
    public async Task Ejecutarlo_dos_veces_no_duplica_los_datos()
    {
        await using var entorno = EntornoServicios.CrearSinEsquema();
        var inicializador = entorno.Obtener<IInicializadorBaseDatos>();

        await inicializador.InicializarAsync();
        var primera = await ContarAsync(entorno);
        await inicializador.InicializarAsync();

        Assert.Equal(primera, await ContarAsync(entorno));
    }

    [Fact]
    public async Task La_semilla_deja_ordenes_en_los_cuatro_estados_vencidas_y_datos_en_los_tres_meses()
    {
        await using var entorno = EntornoServicios.CrearSinEsquema();
        await entorno.Obtener<IInicializadorBaseDatos>().InicializarAsync();
        var ordenes = await entorno.Obtener<IOrdenService>().ListarAsync(null);
        var reportes = entorno.Obtener<IReporteService>();

        Assert.Equal(Enum.GetValues<EstadoOrden>(), ordenes.Select(o => o.Estado).Distinct().Order());
        Assert.Contains(ordenes, o => o.Vencida);
        Assert.NotEmpty(await reportes.OrdenesVencidasAsync());

        var tecnicos = await entorno.Obtener<ICatalogoService>().ListarTecnicosAsync();
        Assert.Equal(1, tecnicos.Count(t => t.CertificacionVenceEl is null));
        Assert.Equal(1, tecnicos.Count(t => t.CertificacionVenceEl is not null && !t.CertificacionVigente));

        var ahora = entorno.Tiempo.GetLocalNow().DateTime;
        foreach (var mesesAtras in new[] { 0, 1, 2 })
        {
            var mes = new DateTime(ahora.Year, ahora.Month, 1).AddMonths(-mesesAtras);
            Assert.NotEmpty(await reportes.HorasPorTecnicoAsync(mes.Year, mes.Month));
            Assert.NotEmpty(await reportes.EquiposConMasFallasAsync(mes.Year, mes.Month));
            var costoEf = await reportes.CostoRepuestosPorHotelAsync(mes.Year, mes.Month);
            Assert.NotEmpty(costoEf);
            Assert.Equal(costoEf, await reportes.CostoRepuestosPorHotelAdoAsync(mes.Year, mes.Month));
        }
    }
}
