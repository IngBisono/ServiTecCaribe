using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using ServiTec.Dominio.Comun;
using ServiTec.Dominio.Ordenes;
using ServiTec.Dominio.Prioridades;
using ServiTec.Servicios.Contratos;
using ServiTec.Servicios.Datos;
using ServiTec.Servicios.Eventos;

namespace ServiTec.Servicios.Servicios;

internal sealed class OrdenService(
    IUnidadTrabajoFactory unidades,
    CalculadoraPrioridad calculadora,
    TimeProvider tiempo,
    IEnumerable<IManejadorOrdenCerrada> manejadores,
    ILogger<OrdenService>? logger = null) : IOrdenService
{
    private readonly ILogger<OrdenService> _logger = logger ?? NullLogger<OrdenService>.Instance;

    private DateTime Ahora => tiempo.GetLocalNow().DateTime;

    public async Task<IReadOnlyList<OrdenResumenDto>> ListarAsync(EstadoOrden? estado, CancellationToken ct = default)
    {
        await using var unidad = unidades.Crear();
        return await unidad.Ordenes.ListarAsync(estado, Ahora, ct);
    }

    public async Task<int> CrearAsync(NuevaOrdenDto orden, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(orden);
        await using var unidad = unidades.Crear();

        var equipo = await unidad.Equipos.ObtenerConHotelAsync(orden.EquipoId, ct)
            ?? throw new ReglaNegocioException("El equipo seleccionado no existe.");

        var prioridad = calculadora.Calcular(equipo, equipo.Hotel!.TipoContrato);
        var nueva = new OrdenTrabajo(equipo, orden.Tipo, orden.Descripcion, prioridad, Ahora);

        unidad.Ordenes.Agregar(nueva);
        await unidad.GuardarAsync(ct);
        return nueva.Id;
    }

    public async Task AsignarAsync(int ordenId, int tecnicoId, CancellationToken ct = default)
    {
        await using var unidad = unidades.Crear();

        var orden = await unidad.Ordenes.ObtenerConEquipoAsync(ordenId, ct) ?? throw OrdenNoExiste();
        var tecnico = await unidad.Tecnicos.ObtenerAsync(tecnicoId, ct)
            ?? throw new ReglaNegocioException("El técnico seleccionado no existe.");

        orden.Asignar(tecnico, DateOnly.FromDateTime(Ahora));
        await unidad.GuardarAsync(ct);
    }

    public async Task IniciarAsync(int ordenId, CancellationToken ct = default)
    {
        await using var unidad = unidades.Crear();

        var orden = await unidad.Ordenes.ObtenerAsync(ordenId, ct) ?? throw OrdenNoExiste();
        orden.Iniciar();
        await unidad.GuardarAsync(ct);
    }

    public async Task CerrarAsync(CierreOrdenDto cierre, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(cierre);
        var evento = await CerrarYGuardarAsync(cierre, ct);
        await PublicarAsync(evento, ct);
    }

    private async Task<OrdenCerradaEvento> CerrarYGuardarAsync(CierreOrdenDto cierre, CancellationToken ct)
    {
        await using var unidad = unidades.Crear();

        var orden = await unidad.Ordenes.ObtenerParaCerrarAsync(cierre.OrdenId, ct) ?? throw OrdenNoExiste();

        var pedidos = cierre.Repuestos ?? [];
        var ids = pedidos.Select(r => r.RepuestoId).Distinct().ToList();
        var repuestos = (await unidad.Repuestos.ObtenerPorIdsAsync(ids, ct)).ToDictionary(r => r.Id);
        var lineas = pedidos
            .Select(p => new LineaRepuesto(
                repuestos.GetValueOrDefault(p.RepuestoId)
                    ?? throw new ReglaNegocioException($"El repuesto {p.RepuestoId} no existe."),
                p.Cantidad))
            .ToList();

        var ahora = Ahora;
        orden.Cerrar(cierre.HorasTrabajadas, lineas, cierre.Temperatura, ahora);
        await unidad.GuardarAsync(ct);

        var equipo = orden.Equipo!;
        return new OrdenCerradaEvento(
            orden.Id,
            equipo.Hotel!.Nombre,
            equipo.Hotel.Email,
            $"{equipo.NombreTipo} {equipo.NumeroSerie}",
            ahora,
            orden.HorasTrabajadas!.Value,
            orden.RepuestosUsados.Sum(r => r.Costo));
    }

    /// <summary>
    /// Se ejecuta después del commit: la orden ya está cerrada y no puede deshacerse porque falle un observador.
    /// Un manejador roto se registra y no impide que los demás se ejecuten.
    /// </summary>
    private async Task PublicarAsync(OrdenCerradaEvento evento, CancellationToken ct)
    {
        foreach (var manejador in manejadores)
        {
            try
            {
                await manejador.ManejarAsync(evento, ct);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogError(ex, "El manejador {Manejador} falló al procesar el cierre de la orden {OrdenId}.",
                    manejador.GetType().Name, evento.OrdenId);
            }
        }
    }

    private static ReglaNegocioException OrdenNoExiste() => new("La orden seleccionada no existe.");
}
