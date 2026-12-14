using ServiTec.Dominio.Comun;
using ServiTec.Dominio.Equipos;
using ServiTec.Dominio.Equipos.Capacidades;
using ServiTec.Dominio.Tecnicos;

namespace ServiTec.Dominio.Ordenes;

/// <summary>
/// Orden de trabajo. Protege sus propias transiciones de estado y las reglas que dependen de
/// las capacidades del equipo (certificación, temperatura), de modo que ninguna pantalla ni servicio
/// pueda dejarla en un estado inválido.
/// </summary>
public class OrdenTrabajo
{
    private readonly List<RepuestoUsado> _repuestosUsados = [];

    private OrdenTrabajo() { } // EF Core

    public OrdenTrabajo(Equipo equipo, TipoOrden tipo, string descripcion, Prioridad prioridad, DateTime fechaCreacion)
    {
        ArgumentNullException.ThrowIfNull(equipo);
        Equipo = equipo;
        EquipoId = equipo.Id;
        Tipo = tipo;
        Descripcion = Validar.TextoObligatorio(descripcion, "La descripción");
        Prioridad = prioridad;
        Estado = EstadoOrden.Abierta;
        FechaCreacion = fechaCreacion;
        FechaLimite = fechaCreacion + PoliticaSla.PlazoPara(prioridad);
    }

    public int Id { get; private set; }
    public int EquipoId { get; private set; }
    public Equipo? Equipo { get; private set; }
    public int? TecnicoId { get; private set; }
    public Tecnico? Tecnico { get; private set; }
    public TipoOrden Tipo { get; private set; }
    public string Descripcion { get; private set; } = string.Empty;
    public EstadoOrden Estado { get; private set; }
    public Prioridad Prioridad { get; private set; }
    public DateTime FechaCreacion { get; private set; }
    public DateTime FechaLimite { get; private set; }
    public DateTime? FechaCierre { get; private set; }
    public decimal? HorasTrabajadas { get; private set; }
    public decimal? TemperaturaRegistrada { get; private set; }
    public IReadOnlyCollection<RepuestoUsado> RepuestosUsados => _repuestosUsados.AsReadOnly();

    public bool EstaVencida(DateTime ahora) => Estado != EstadoOrden.Cerrada && FechaLimite < ahora;

    public void Asignar(Tecnico tecnico, DateOnly hoy)
    {
        ArgumentNullException.ThrowIfNull(tecnico);
        ExigirEstado(EstadoOrden.Abierta, "asignar");
        if (EquipoCargado() is IRequiereCertificacion)
            Validar.Que(tecnico.TieneCertificacionVigente(hoy),
                $"{tecnico.Nombre} no tiene certificación vigente para atender este equipo.");

        Tecnico = tecnico;
        TecnicoId = tecnico.Id;
        Estado = EstadoOrden.Asignada;
    }

    public void Iniciar()
    {
        ExigirEstado(EstadoOrden.Asignada, "iniciar");
        Estado = EstadoOrden.EnProceso;
    }

    /// <summary>
    /// Cierra la orden: registra horas y temperatura, descuenta el inventario y, si es preventiva,
    /// actualiza el último mantenimiento del equipo. Valida todo antes de modificar nada, para no
    /// dejar el inventario a medio descontar si una línea falla.
    /// </summary>
    public void Cerrar(decimal horasTrabajadas, IEnumerable<LineaRepuesto> repuestos, decimal? temperatura, DateTime ahora)
    {
        ArgumentNullException.ThrowIfNull(repuestos);
        ExigirEstado(EstadoOrden.EnProceso, "cerrar");
        Validar.Que(horasTrabajadas > 0, "Las horas trabajadas deben ser mayores que cero.");
        Validar.Que(ahora >= FechaCreacion, "La fecha de cierre no puede ser anterior a la creación.");

        var equipo = EquipoCargado();
        ValidarTemperatura(equipo, temperatura);

        var lineas = repuestos.ToList();
        ValidarRepuestos(lineas);

        foreach (var linea in lineas)
        {
            linea.Repuesto.Descontar(linea.Cantidad);
            _repuestosUsados.Add(new RepuestoUsado(linea.Repuesto, linea.Cantidad));
        }

        HorasTrabajadas = horasTrabajadas;
        TemperaturaRegistrada = temperatura;
        FechaCierre = ahora;
        Estado = EstadoOrden.Cerrada;

        if (Tipo == TipoOrden.Preventiva)
            equipo.RegistrarMantenimiento(DateOnly.FromDateTime(ahora));
    }

    private static void ValidarTemperatura(Equipo equipo, decimal? temperatura)
    {
        if (equipo is IRegistraTemperatura)
            Validar.Que(temperatura.HasValue, "Este equipo exige registrar la temperatura de la visita.");
        else
            Validar.Que(!temperatura.HasValue, "Este equipo no registra temperatura.");
    }

    private static void ValidarRepuestos(List<LineaRepuesto> lineas)
    {
        Validar.Que(lineas.All(l => l.Cantidad > 0), "La cantidad de cada repuesto debe ser mayor que cero.");
        Validar.Que(lineas.Select(l => l.Repuesto).Distinct().Count() == lineas.Count,
            "Un repuesto aparece más de una vez; indique la cantidad total en una sola línea.");
        var sinStock = lineas.FirstOrDefault(l => !l.Repuesto.HayStockPara(l.Cantidad));
        Validar.Que(sinStock.Repuesto is null,
            $"Stock insuficiente de {sinStock.Repuesto?.Nombre}: hay {sinStock.Repuesto?.Stock}, se piden {sinStock.Cantidad}.");
    }

    private void ExigirEstado(EstadoOrden esperado, string accion) =>
        Validar.Que(Estado == esperado, $"No se puede {accion} una orden en estado {Estado}.");

    /// <summary>Las reglas dependen del tipo de equipo, así que el servicio debe cargarlo junto con la orden.</summary>
    private Equipo EquipoCargado() =>
        Equipo ?? throw new InvalidOperationException("El equipo de la orden no está cargado.");
}
