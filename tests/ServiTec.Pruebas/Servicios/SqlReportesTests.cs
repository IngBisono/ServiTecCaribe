using Microsoft.EntityFrameworkCore;
using ServiTec.Servicios.Datos;

namespace ServiTec.Pruebas.Servicios;

/// <summary>Comprueba sobre el SQL generado que los filtros, agrupaciones y sumas ocurren en la base.</summary>
public class SqlReportesTests : IAsyncLifetime
{
    private static readonly DateTime Desde = new(2026, 11, 1);
    private static readonly DateTime Hasta = new(2026, 12, 1);

    private EntornoServicios _entorno = null!;

    public async Task InitializeAsync() => _entorno = await EntornoServicios.CrearConEsquemaAsync();

    public async Task DisposeAsync() => await _entorno.DisposeAsync();

    private Task<string> SqlAsync<T>(Func<ServiTecDbContext, IQueryable<T>> consulta) =>
        _entorno.ConsultarAsync(c => Task.FromResult(consulta(c).ToQueryString()));

    [Fact]
    public async Task Horas_por_tecnico_filtra_agrupa_suma_y_ordena_en_SQL()
    {
        var sql = await SqlAsync(c => ReportesCD.ConsultaHorasPorTecnico(c, Desde, Hasta));

        Assert.Contains("WHERE", sql);
        Assert.Contains("GROUP BY", sql);
        Assert.Contains("SUM(", sql);
        Assert.Contains("ORDER BY", sql);
    }

    [Fact]
    public async Task Equipos_con_fallas_agrupa_cuenta_ordena_y_limita_en_SQL()
    {
        var sql = await SqlAsync(c => ReportesCD.ConsultaEquiposConFallas(c, Desde, Hasta));

        Assert.Contains("GROUP BY", sql);
        Assert.Contains("COUNT(*)", sql);
        Assert.Contains("ORDER BY", sql);
        Assert.Contains("LIMIT @__p", sql);
    }

    [Fact]
    public async Task Costo_de_repuestos_une_agrupa_suma_y_ordena_en_SQL_sin_funciones_de_EF()
    {
        var sql = await SqlAsync(c => ReportesCD.ConsultaCostoRepuestosPorHotel(c, Desde, Hasta));

        Assert.Contains("JOIN", sql);
        Assert.Contains("GROUP BY", sql);
        Assert.Contains("SUM(", sql);
        Assert.Contains("CAST", sql);
        Assert.Contains("ORDER BY", sql);
        Assert.DoesNotContain("ef_", sql);
    }

    [Fact]
    public async Task Ordenes_vencidas_filtra_y_ordena_en_SQL()
    {
        var sql = await SqlAsync(c => ReportesCD.ConsultaOrdenesVencidas(c, new DateTime(2026, 12, 13, 10, 0, 0)));

        Assert.Contains("WHERE", sql);
        Assert.Contains("\"FechaLimite\" <", sql);
        Assert.Contains("ORDER BY", sql);
    }
}
