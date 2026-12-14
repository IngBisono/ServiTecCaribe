using Microsoft.EntityFrameworkCore;
using ServiTec.Dominio.Ordenes;
using ServiTec.Servicios.Contratos;

namespace ServiTec.Servicios.Datos;

/// <summary>
/// Reportes con EF Core. Cada llamada crea su propio contexto de solo lectura. Filtros, agrupaciones y
/// sumas se ejecutan en SQL; en memoria solo se redondea y se da nombre legible a lo ya agregado.
/// </summary>
internal sealed class ReportesCD(IDbContextFactory<ServiTecDbContext> fabrica) : IReportesCD
{
    // El proveedor SQLite guarda decimal como TEXT y no puede sumarlo ni ordenarlo en la base. Se convierte a
    // double (REAL) dentro de la consulta para que SUM lo haga SQLite, y el total se redondea a decimal al final.
    // Con propiedades de inicialización y no constructor: EF Core no puede ordenar por un valor agregado
    // si la proyección se enlaza por constructor.
    internal sealed class FilaHoras { public int TecnicoId { get; init; } public string Tecnico { get; init; } = ""; public double Horas { get; init; } }
    internal sealed class FilaFallas { public int EquipoId { get; init; } public int Fallas { get; init; } }
    internal sealed class FilaCosto { public int HotelId { get; init; } public string Hotel { get; init; } = ""; public double Costo { get; init; } }

    internal static IQueryable<FilaHoras> ConsultaHorasPorTecnico(ServiTecDbContext contexto, DateTime desde, DateTime hasta) =>
        contexto.Ordenes.AsNoTracking()
            .Where(o => o.Estado == EstadoOrden.Cerrada && o.TecnicoId != null
                        && o.FechaCierre >= desde && o.FechaCierre < hasta)
            .GroupBy(o => new { Id = o.TecnicoId!.Value, o.Tecnico!.Nombre })
            .Select(g => new FilaHoras { TecnicoId = g.Key.Id, Tecnico = g.Key.Nombre, Horas = g.Sum(o => (double)(o.HorasTrabajadas ?? 0m)) })
            .OrderByDescending(f => f.Horas).ThenBy(f => f.Tecnico);

    internal static IQueryable<FilaFallas> ConsultaEquiposConFallas(ServiTecDbContext contexto, DateTime desde, DateTime hasta) =>
        contexto.Ordenes.AsNoTracking()
            .Where(o => o.Tipo == TipoOrden.Correctiva && o.FechaCreacion >= desde && o.FechaCreacion < hasta)
            .GroupBy(o => o.EquipoId)
            .Select(g => new FilaFallas { EquipoId = g.Key, Fallas = g.Count() })
            .OrderByDescending(f => f.Fallas).ThenBy(f => f.EquipoId)
            .Take(10);

    internal static IQueryable<FilaCosto> ConsultaCostoRepuestosPorHotel(ServiTecDbContext contexto, DateTime desde, DateTime hasta) =>
        contexto.Ordenes.AsNoTracking()
            .Where(o => o.Estado == EstadoOrden.Cerrada && o.FechaCierre >= desde && o.FechaCierre < hasta)
            .SelectMany(o => o.RepuestosUsados, (o, ru) => new
            {
                HotelId = o.Equipo!.HotelId,
                Hotel = o.Equipo.Hotel!.Nombre,
                ru.Cantidad,
                ru.CostoUnitario
            })
            .GroupBy(x => new { x.HotelId, x.Hotel })
            .Select(g => new FilaCosto { HotelId = g.Key.HotelId, Hotel = g.Key.Hotel, Costo = g.Sum(x => (double)x.Cantidad * (double)x.CostoUnitario) })
            .OrderByDescending(f => f.Costo).ThenBy(f => f.Hotel);

    internal static IQueryable<OrdenesVencidasFila> ConsultaOrdenesVencidas(ServiTecDbContext contexto, DateTime ahora) =>
        contexto.Ordenes.AsNoTracking()
            .Where(o => o.Estado != EstadoOrden.Cerrada && o.FechaLimite < ahora)
            .OrderBy(o => o.FechaLimite).ThenBy(o => o.Id)
            .Select(o => new OrdenesVencidasFila(o.Id, o.Equipo!.Hotel!.Nombre, o.Equipo!, o.Prioridad, o.FechaLimite));

    // Se materializa el equipo porque su nombre legible (NombreTipo) es lógica de dominio; el orden ya viene de SQL.
    internal sealed record OrdenesVencidasFila(
        int OrdenId, string Hotel, ServiTec.Dominio.Equipos.Equipo Equipo, Prioridad Prioridad, DateTime FechaLimite);

    public async Task<IReadOnlyList<HorasPorTecnicoDto>> HorasPorTecnicoAsync(DateTime desde, DateTime hasta, CancellationToken ct)
    {
        await using var contexto = await fabrica.CreateDbContextAsync(ct);
        var filas = await ConsultaHorasPorTecnico(contexto, desde, hasta).ToListAsync(ct);
        return filas.Select(f => new HorasPorTecnicoDto(f.Tecnico, Redondear(f.Horas))).ToList();
    }

    public async Task<IReadOnlyList<EquipoConFallasDto>> EquiposConMasFallasAsync(DateTime desde, DateTime hasta, CancellationToken ct)
    {
        await using var contexto = await fabrica.CreateDbContextAsync(ct);
        var top = await ConsultaEquiposConFallas(contexto, desde, hasta).ToListAsync(ct);
        if (top.Count == 0)
            return [];

        // Segunda consulta acotada a los 10 equipos ya elegidos en SQL, solo para nombrarlos.
        var ids = top.Select(f => f.EquipoId).ToList();
        var equipos = await contexto.Equipos.AsNoTracking()
            .Where(e => ids.Contains(e.Id))
            .Select(e => new { Equipo = e, Hotel = e.Hotel!.Nombre })
            .ToDictionaryAsync(x => x.Equipo.Id, ct);

        return top
            .Select(f =>
            {
                var datos = equipos[f.EquipoId];
                return new EquipoConFallasDto(f.EquipoId, datos.Hotel, $"{datos.Equipo.NombreTipo} {datos.Equipo.NumeroSerie}", f.Fallas);
            })
            .ToList();
    }

    public async Task<IReadOnlyList<CostoRepuestosHotelDto>> CostoRepuestosPorHotelAsync(DateTime desde, DateTime hasta, CancellationToken ct)
    {
        await using var contexto = await fabrica.CreateDbContextAsync(ct);
        var filas = await ConsultaCostoRepuestosPorHotel(contexto, desde, hasta).ToListAsync(ct);
        return filas.Select(f => new CostoRepuestosHotelDto(f.Hotel, Redondear(f.Costo))).ToList();
    }

    public async Task<IReadOnlyList<OrdenVencidaDto>> OrdenesVencidasAsync(DateTime ahora, CancellationToken ct)
    {
        await using var contexto = await fabrica.CreateDbContextAsync(ct);
        var filas = await ConsultaOrdenesVencidas(contexto, ahora).ToListAsync(ct);
        return filas
            .Select(f => new OrdenVencidaDto(
                f.OrdenId, f.Hotel, $"{f.Equipo.NombreTipo} {f.Equipo.NumeroSerie}", f.Prioridad, f.FechaLimite,
                (ahora - f.FechaLimite).TotalHours))
            .ToList();
    }

    internal static decimal Redondear(double valor) => Math.Round((decimal)valor, 2, MidpointRounding.AwayFromZero);
}
