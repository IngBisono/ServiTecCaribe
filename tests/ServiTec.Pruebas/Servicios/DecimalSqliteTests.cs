using Microsoft.EntityFrameworkCore;
using ServiTec.Dominio.Inventario;

namespace ServiTec.Pruebas.Servicios;

/// <summary>
/// Evidencia del riesgo conocido: SQLite guarda decimal como TEXT y EF Core no puede sumarlo ni ordenarlo
/// en la base. La solución elegida es convertir a double dentro de la consulta (SUM sobre REAL).
/// </summary>
public class DecimalSqliteTests
{
    private static async Task<EntornoServicios> CrearConRepuestosAsync()
    {
        var entorno = await EntornoServicios.CrearConEsquemaAsync();
        await entorno.GuardarAsync(c => c.Repuestos.AddRange(
            new Repuesto("R-1", "Filtro", 10.10m, 5),
            new Repuesto("R-2", "Correa", 20.20m, 5),
            new Repuesto("R-3", "Sensor", 100.05m, 5)));
        return entorno;
    }

    [Fact]
    public async Task El_decimal_se_guarda_como_texto()
    {
        await using var entorno = await CrearConRepuestosAsync();

        var tipos = await entorno.ConsultarAsync(c => c.Database
            .SqlQueryRaw<string>("SELECT DISTINCT typeof(CostoUnitario) AS Value FROM Repuestos").ToListAsync());

        Assert.Equal(["text"], tipos);
    }

    [Fact]
    public async Task EF_Core_no_puede_ordenar_ni_calcular_maximos_sobre_decimal()
    {
        await using var entorno = await CrearConRepuestosAsync();

        await Assert.ThrowsAsync<NotSupportedException>(() =>
            entorno.ConsultarAsync(c => c.Repuestos.OrderBy(r => r.CostoUnitario).ToListAsync()));
        await Assert.ThrowsAsync<NotSupportedException>(() =>
            entorno.ConsultarAsync(c => c.Repuestos.MaxAsync(r => r.CostoUnitario)));
        // Los reportes necesitan justamente esto: ordenar los hoteles por su total de costo.
        await Assert.ThrowsAsync<NotSupportedException>(() =>
            entorno.ConsultarAsync(c => c.Repuestos
                .GroupBy(r => r.Stock).Select(g => g.Sum(r => r.CostoUnitario)).OrderByDescending(t => t).ToListAsync()));
    }

    [Fact]
    public async Task Sum_sobre_decimal_se_traduce_con_una_funcion_propia_de_EF_que_ADO_NET_no_tiene()
    {
        await using var entorno = await CrearConRepuestosAsync();

        var (total, sql) = await entorno.ConsultarAsync(async c =>
        {
            var consulta = c.Repuestos.GroupBy(r => r.Stock).Select(g => g.Sum(r => r.CostoUnitario));
            return (await consulta.SingleAsync(), consulta.ToQueryString());
        });

        Assert.Equal(130.35m, total);
        Assert.Contains("ef_sum", sql);
    }

    [Fact]
    public async Task Convertir_a_double_dentro_de_la_consulta_suma_y_ordena_en_la_base()
    {
        await using var entorno = await CrearConRepuestosAsync();

        var (totales, sql) = await entorno.ConsultarAsync(async c =>
        {
            var consulta = c.Repuestos
                .GroupBy(r => r.Id)
                .Select(g => g.Sum(r => (double)r.CostoUnitario * (double)r.Stock))
                .OrderByDescending(t => t);
            return (await consulta.ToListAsync(), consulta.ToQueryString());
        });

        Assert.Equal([500.25m, 101.00m, 50.50m], totales.Select(t => Math.Round((decimal)t, 2)));
        Assert.Contains("CAST", sql);
        Assert.Contains("ORDER BY", sql);
        Assert.DoesNotContain("ef_sum", sql);
    }
}
