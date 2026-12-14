using ServiTec.Dominio.Comun;
using ServiTec.Dominio.Hoteles;
using ServiTec.Dominio.Ordenes;
using ServiTec.Servicios.Contratos;

namespace ServiTec.Pruebas.Presentacion;

/// <summary>Datos de ejemplo para los ViewModels; cada prueba solo fija lo que le importa.</summary>
internal static class DatosVm
{
    public static HotelDto Hotel(int id, string nombre = "Hotel Arena Blanca") =>
        new(id, nombre, TipoContrato.Premium);

    public static EquipoDto Equipo(
        int id,
        int hotelId,
        bool trasladable = false,
        bool enTaller = false,
        bool registraTemperatura = false) =>
        new(
            id,
            hotelId,
            "Aire acondicionado",
            $"AC-{id:000}",
            "Carrier",
            "Lobby",
            new DateOnly(2025, 1, 15),
            null,
            new DateOnly(2027, 1, 15),
            trasladable,
            enTaller,
            false,
            registraTemperatura);

    public static OrdenResumenDto Orden(
        int id,
        EstadoOrden estado = EstadoOrden.Abierta,
        bool registraTemperatura = false,
        TipoOrden tipo = TipoOrden.Correctiva) =>
        new(
            id,
            "Hotel Arena Blanca",
            10,
            "AC-010",
            tipo,
            $"Orden {id}",
            estado,
            Prioridad.Media,
            new DateTime(2026, 12, 13, 8, 0, 0),
            new DateTime(2026, 12, 13, 16, 0, 0),
            estado == EstadoOrden.Abierta ? null : "Técnico",
            false,
            registraTemperatura);

    public static TecnicoDto Tecnico(int id, string nombre = "Ana") =>
        new(id, nombre, new DateOnly(2027, 12, 13), true);

    public static RepuestoDto Repuesto(int id, string nombre = "Filtro", decimal costo = 10m, int stock = 100) =>
        new(id, $"R-{id:000}", nombre, costo, stock);
}

/// <summary>Servicio de órdenes en memoria. Registra cada llamada aceptada y puede fallar con una regla de negocio.</summary>
internal sealed class OrdenServiceFalso : IOrdenService
{
    private int _siguienteId = 100;

    public List<OrdenResumenDto> Ordenes { get; } = [];
    public List<EstadoOrden?> FiltrosConsultados { get; } = [];
    public List<NuevaOrdenDto> OrdenesCreadas { get; } = [];
    public List<(int OrdenId, int TecnicoId)> OrdenesAsignadas { get; } = [];
    public List<int> OrdenesIniciadas { get; } = [];
    public List<CierreOrdenDto> OrdenesCerradas { get; } = [];

    public ReglaNegocioException? ErrorAlCrear { get; set; }
    public ReglaNegocioException? ErrorAlAsignar { get; set; }
    public ReglaNegocioException? ErrorAlIniciar { get; set; }
    public ReglaNegocioException? ErrorAlCerrar { get; set; }

    public Task<IReadOnlyList<OrdenResumenDto>> ListarAsync(EstadoOrden? estado, CancellationToken ct = default)
    {
        FiltrosConsultados.Add(estado);
        IReadOnlyList<OrdenResumenDto> lista = Ordenes.Where(o => estado is null || o.Estado == estado).ToList();
        return Task.FromResult(lista);
    }

    public Task<int> CrearAsync(NuevaOrdenDto orden, CancellationToken ct = default)
    {
        if (ErrorAlCrear is { } error)
        {
            return Task.FromException<int>(error);
        }

        var id = _siguienteId++;
        OrdenesCreadas.Add(orden);
        Ordenes.Add(DatosVm.Orden(id));
        return Task.FromResult(id);
    }

    public Task AsignarAsync(int ordenId, int tecnicoId, CancellationToken ct = default)
    {
        if (ErrorAlAsignar is { } error)
        {
            return Task.FromException(error);
        }

        OrdenesAsignadas.Add((ordenId, tecnicoId));
        CambiarOrden(ordenId, o => o with { Estado = EstadoOrden.Asignada, Tecnico = $"Técnico {tecnicoId}" });
        return Task.CompletedTask;
    }

    public Task IniciarAsync(int ordenId, CancellationToken ct = default)
    {
        if (ErrorAlIniciar is { } error)
        {
            return Task.FromException(error);
        }

        OrdenesIniciadas.Add(ordenId);
        CambiarOrden(ordenId, o => o with { Estado = EstadoOrden.EnProceso });
        return Task.CompletedTask;
    }

    public Task CerrarAsync(CierreOrdenDto cierre, CancellationToken ct = default)
    {
        if (ErrorAlCerrar is { } error)
        {
            return Task.FromException(error);
        }

        OrdenesCerradas.Add(cierre);
        CambiarOrden(cierre.OrdenId, o => o with { Estado = EstadoOrden.Cerrada });
        return Task.CompletedTask;
    }

    private void CambiarOrden(int ordenId, Func<OrdenResumenDto, OrdenResumenDto> cambio)
    {
        var indice = Ordenes.FindIndex(o => o.Id == ordenId);
        Ordenes[indice] = cambio(Ordenes[indice]);
    }
}

/// <summary>Servicio de equipos en memoria, con el cambio de estado «en taller» reflejado en la lista.</summary>
internal sealed class EquipoServiceFalso : IEquipoService
{
    public List<HotelDto> Hoteles { get; } = [];
    public List<EquipoDto> Equipos { get; } = [];
    public List<int> HotelesConsultados { get; } = [];
    public List<int> EquiposEnviadosAlTaller { get; } = [];
    public List<int> EquiposRetornados { get; } = [];

    public ReglaNegocioException? ErrorAlEnviarAlTaller { get; set; }
    public ReglaNegocioException? ErrorAlRetornar { get; set; }

    public Task<IReadOnlyList<HotelDto>> ListarHotelesAsync(CancellationToken ct = default)
    {
        IReadOnlyList<HotelDto> lista = Hoteles.ToList();
        return Task.FromResult(lista);
    }

    public Task<IReadOnlyList<EquipoDto>> ListarPorHotelAsync(int hotelId, CancellationToken ct = default)
    {
        HotelesConsultados.Add(hotelId);
        IReadOnlyList<EquipoDto> lista = Equipos.Where(e => e.HotelId == hotelId).ToList();
        return Task.FromResult(lista);
    }

    public Task EnviarAlTallerAsync(int equipoId, CancellationToken ct = default)
    {
        if (ErrorAlEnviarAlTaller is { } error)
        {
            return Task.FromException(error);
        }

        EquiposEnviadosAlTaller.Add(equipoId);
        CambiarEquipo(equipoId, e => e with { EnTaller = true });
        return Task.CompletedTask;
    }

    public Task RetornarDelTallerAsync(int equipoId, CancellationToken ct = default)
    {
        if (ErrorAlRetornar is { } error)
        {
            return Task.FromException(error);
        }

        EquiposRetornados.Add(equipoId);
        CambiarEquipo(equipoId, e => e with { EnTaller = false });
        return Task.CompletedTask;
    }

    private void CambiarEquipo(int equipoId, Func<EquipoDto, EquipoDto> cambio)
    {
        var indice = Equipos.FindIndex(e => e.Id == equipoId);
        Equipos[indice] = cambio(Equipos[indice]);
    }
}

/// <summary>Catálogo de técnicos y repuestos en memoria.</summary>
internal sealed class CatalogoServiceFalso : ICatalogoService
{
    public List<TecnicoDto> Tecnicos { get; } = [];
    public List<RepuestoDto> Repuestos { get; } = [];
    public int ConsultasDeRepuestos { get; private set; }

    public ReglaNegocioException? ErrorAlListarTecnicos { get; set; }

    public Task<IReadOnlyList<TecnicoDto>> ListarTecnicosAsync(CancellationToken ct = default)
    {
        if (ErrorAlListarTecnicos is { } error)
        {
            return Task.FromException<IReadOnlyList<TecnicoDto>>(error);
        }

        IReadOnlyList<TecnicoDto> lista = Tecnicos.ToList();
        return Task.FromResult(lista);
    }

    public Task<IReadOnlyList<RepuestoDto>> ListarRepuestosAsync(CancellationToken ct = default)
    {
        ConsultasDeRepuestos++;
        IReadOnlyList<RepuestoDto> lista = Repuestos.ToList();
        return Task.FromResult(lista);
    }
}

/// <summary>Reportes en memoria. Registra los períodos consultados y devuelve colecciones fijas por reporte.</summary>
internal sealed class ReporteServiceFalso : IReporteService
{
    public List<HorasPorTecnicoDto> HorasPorTecnico { get; } = [];
    public List<EquipoConFallasDto> EquiposConMasFallas { get; } = [];
    public List<CostoRepuestosHotelDto> CostoRepuestos { get; } = [];
    public List<CostoRepuestosHotelDto> CostoRepuestosAdo { get; } = [];
    public List<OrdenVencidaDto> OrdenesVencidas { get; } = [];
    public List<(int Anio, int Mes)> PeriodosConsultados { get; } = [];

    public ReglaNegocioException? ErrorAlGenerar { get; set; }

    public Task<IReadOnlyList<HorasPorTecnicoDto>> HorasPorTecnicoAsync(int anio, int mes, CancellationToken ct = default)
    {
        PeriodosConsultados.Add((anio, mes));
        if (ErrorAlGenerar is { } error)
        {
            return Task.FromException<IReadOnlyList<HorasPorTecnicoDto>>(error);
        }

        IReadOnlyList<HorasPorTecnicoDto> lista = HorasPorTecnico.ToList();
        return Task.FromResult(lista);
    }

    public Task<IReadOnlyList<EquipoConFallasDto>> EquiposConMasFallasAsync(int anio, int mes, CancellationToken ct = default)
    {
        PeriodosConsultados.Add((anio, mes));
        IReadOnlyList<EquipoConFallasDto> lista = EquiposConMasFallas.ToList();
        return Task.FromResult(lista);
    }

    public Task<IReadOnlyList<CostoRepuestosHotelDto>> CostoRepuestosPorHotelAsync(int anio, int mes, CancellationToken ct = default)
    {
        PeriodosConsultados.Add((anio, mes));
        IReadOnlyList<CostoRepuestosHotelDto> lista = CostoRepuestos.ToList();
        return Task.FromResult(lista);
    }

    public Task<IReadOnlyList<CostoRepuestosHotelDto>> CostoRepuestosPorHotelAdoAsync(int anio, int mes, CancellationToken ct = default)
    {
        PeriodosConsultados.Add((anio, mes));
        IReadOnlyList<CostoRepuestosHotelDto> lista = CostoRepuestosAdo.ToList();
        return Task.FromResult(lista);
    }

    public Task<IReadOnlyList<OrdenVencidaDto>> OrdenesVencidasAsync(CancellationToken ct = default)
    {
        IReadOnlyList<OrdenVencidaDto> lista = OrdenesVencidas.ToList();
        return Task.FromResult(lista);
    }
}
