using Microsoft.EntityFrameworkCore;
using ServiTec.Dominio.Equipos.Capacidades;
using ServiTec.Dominio.Ordenes;
using ServiTec.Servicios.Contratos;

namespace ServiTec.Servicios.Datos;

internal sealed class OrdenesCD(ServiTecDbContext contexto) : IOrdenesCD
{
    public async Task<IReadOnlyList<OrdenResumenDto>> ListarAsync(EstadoOrden? estado, DateTime ahora, CancellationToken ct)
    {
        var consulta = contexto.Ordenes.AsNoTracking();
        if (estado is { } filtro)
            consulta = consulta.Where(o => o.Estado == filtro);

        // Filtro, orden, joins y "vencida" se resuelven en SQL. Se trae la fila del equipo (y no solo
        // sus columnas) porque su nombre legible y sus capacidades son lógica de dominio no traducible.
        var filas = await consulta
            .OrderByDescending(o => o.FechaCreacion).ThenByDescending(o => o.Id)
            .Select(o => new
            {
                o.Id,
                Hotel = o.Equipo!.Hotel!.Nombre,
                Equipo = o.Equipo!,
                o.Tipo,
                o.Descripcion,
                o.Estado,
                o.Prioridad,
                o.FechaCreacion,
                o.FechaLimite,
                Tecnico = o.Tecnico != null ? o.Tecnico.Nombre : null,
                Vencida = o.Estado != EstadoOrden.Cerrada && o.FechaLimite < ahora
            })
            .ToListAsync(ct);

        return filas
            .Select(f => new OrdenResumenDto(
                f.Id, f.Hotel, f.Equipo.Id, $"{f.Equipo.NombreTipo} {f.Equipo.NumeroSerie}", f.Tipo, f.Descripcion,
                f.Estado, f.Prioridad, f.FechaCreacion, f.FechaLimite, f.Tecnico, f.Vencida,
                f.Equipo is IRegistraTemperatura))
            .ToList();
    }

    public Task<OrdenTrabajo?> ObtenerAsync(int id, CancellationToken ct) =>
        contexto.Ordenes.FirstOrDefaultAsync(o => o.Id == id, ct);

    public Task<OrdenTrabajo?> ObtenerConEquipoAsync(int id, CancellationToken ct) =>
        contexto.Ordenes.Include(o => o.Equipo).FirstOrDefaultAsync(o => o.Id == id, ct);

    public Task<OrdenTrabajo?> ObtenerParaCerrarAsync(int id, CancellationToken ct) =>
        contexto.Ordenes
            .Include(o => o.Equipo).ThenInclude(e => e!.Hotel)
            .Include(o => o.RepuestosUsados)
            .FirstOrDefaultAsync(o => o.Id == id, ct);

    public void Agregar(OrdenTrabajo orden) => contexto.Ordenes.Add(orden);
}
