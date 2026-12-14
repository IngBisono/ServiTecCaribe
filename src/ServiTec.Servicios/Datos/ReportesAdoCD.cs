using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using ServiTec.Dominio.Ordenes;
using ServiTec.Servicios.Contratos;

namespace ServiTec.Servicios.Datos;

internal sealed class ReportesAdoCD(IDbContextFactory<ServiTecDbContext> fabrica) : IReportesAdoCD
{
    // Mismo cálculo que ReportesCD: CAST a REAL porque decimal se guarda como TEXT en SQLite.
    internal const string SqlCostoRepuestosPorHotel = """
        SELECT h.Nombre AS Hotel, SUM(ru.Cantidad * CAST(ru.CostoUnitario AS REAL)) AS Costo
        FROM Ordenes o
        INNER JOIN RepuestosUsados ru ON ru.OrdenTrabajoId = o.Id
        INNER JOIN Equipos e ON e.Id = o.EquipoId
        INNER JOIN Hoteles h ON h.Id = e.HotelId
        WHERE o.Estado = @cerrada AND o.FechaCierre >= @desde AND o.FechaCierre < @hasta
        GROUP BY h.Id, h.Nombre
        ORDER BY Costo DESC, h.Nombre
        """;

    public async Task<IReadOnlyList<CostoRepuestosHotelDto>> CostoRepuestosPorHotelAsync(DateTime desde, DateTime hasta, CancellationToken ct)
    {
        // La conexión sale de un contexto creado con la fábrica (y no de una cadena aparte) para que ADO.NET
        // use exactamente la misma base y configuración que EF Core, incluso con una base en memoria en las pruebas.
        await using var contexto = await fabrica.CreateDbContextAsync(ct);
        await contexto.Database.OpenConnectionAsync(ct);
        var conexion = (SqliteConnection)contexto.Database.GetDbConnection();

        await using var comando = new SqliteCommand(SqlCostoRepuestosPorHotel, conexion);
        comando.Parameters.AddWithValue("@cerrada", nameof(EstadoOrden.Cerrada));
        comando.Parameters.AddWithValue("@desde", desde);
        comando.Parameters.AddWithValue("@hasta", hasta);

        var resultado = new List<CostoRepuestosHotelDto>();
        await using var lector = await comando.ExecuteReaderAsync(ct);
        while (await lector.ReadAsync(ct))
            resultado.Add(new CostoRepuestosHotelDto(lector.GetString(0), ReportesCD.Redondear(lector.GetDouble(1))));
        return resultado;
    }
}
