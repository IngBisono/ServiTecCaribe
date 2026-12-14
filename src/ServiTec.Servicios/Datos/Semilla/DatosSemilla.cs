using ServiTec.Dominio.Equipos;
using ServiTec.Dominio.Hoteles;
using ServiTec.Dominio.Inventario;
using ServiTec.Dominio.Ordenes;
using ServiTec.Dominio.Prioridades;
using ServiTec.Dominio.Tecnicos;

namespace ServiTec.Servicios.Datos.Semilla;

/// <summary>
/// Datos de ejemplo para la demostración. Todo se crea con los constructores y métodos del dominio
/// (Asignar, Iniciar, Cerrar con fechas pasadas), así que cumple las mismas reglas que la aplicación real.
/// Las fechas son relativas a «ahora» para que el mes actual y los dos anteriores siempre tengan datos.
/// </summary>
internal static class DatosSemilla
{
    private sealed record Linea(string Repuesto, int Cantidad);

    public static void Sembrar(ServiTecDbContext contexto, DateTime ahora)
    {
        var hoy = DateOnly.FromDateTime(ahora);
        var calculadora = new CalculadoraPrioridad(ReglasPrioridadIniciales.Crear());

        var premium = new Hotel("Hotel Bávaro Sol", "mantenimiento@bavarosol.example", TipoContrato.Premium);
        var basico = new Hotel("Resort Cap Cana Azul", "operaciones@capcanaazul.example", TipoContrato.Basico);
        var garantia = new Hotel("Playa Macao Palace", "tecnico@macaopalace.example", TipoContrato.GarantiaFabrica);

        var instalacion = hoy.AddYears(-2);
        var equipos = new Equipo[]
        {
            new Ascensor(premium, "AS-001", "Otis", "Torre A", instalacion, hoy),
            new Ascensor(premium, "AS-002", "Schindler", "Torre B", instalacion, hoy),
            new Caldera(premium, "CA-001", "Bosch", "Cuarto de máquinas", instalacion, hoy),
            new AireAcondicionado(premium, "AC-001", "Carrier", "Lobby", instalacion, hoy),
            new CamaraFrigorifica(premium, "CF-001", "Daikin", "Cocina principal", instalacion, hoy, -22m, -18m),
            new PlantaElectrica(premium, "PE-001", "Caterpillar", "Patio de servicio", instalacion, hoy, 6m),
            new AireAcondicionado(basico, "AC-002", "Trane", "Restaurante", instalacion, hoy),
            new AireAcondicionado(basico, "AC-003", "LG", "Sala de eventos", instalacion, hoy),
            new Caldera(basico, "CA-002", "Rheem", "Lavandería", instalacion, hoy),
            new CamaraFrigorifica(basico, "CF-002", "Daikin", "Bodega de carnes", instalacion, hoy, 0m, 4m),
            new PlantaElectrica(basico, "PE-002", "Cummins", "Zona técnica", instalacion, hoy, 3m),
            new Ascensor(garantia, "AS-003", "Otis", "Torre Principal", instalacion, hoy),
            new AireAcondicionado(garantia, "AC-004", "Mitsubishi", "Recepción", instalacion, hoy),
            new Caldera(garantia, "CA-003", "Viessmann", "Spa", instalacion, hoy),
            new CamaraFrigorifica(garantia, "CF-003", "Carrier", "Cocina del buffet", instalacion, hoy, -20m, -16m),
        }.ToDictionary(e => e.NumeroSerie);

        var ana = new Tecnico("Ana Pérez", hoy.AddMonths(8));
        var carlos = new Tecnico("Carlos Mejía", hoy.AddMonths(3));
        var luis = new Tecnico("Luis Gómez");
        var marta = new Tecnico("Marta Rosario", hoy.AddDays(-30));
        var tecnicos = new Dictionary<string, Tecnico> { ["ana"] = ana, ["carlos"] = carlos, ["luis"] = luis, ["marta"] = marta };

        var repuestos = new[]
        {
            new Repuesto("FIL-001", "Filtro de aire", 18.50m, 400),
            new Repuesto("CMP-010", "Compresor hermético", 1250.00m, 40),
            new Repuesto("CAP-020", "Capacitor de arranque", 45.75m, 200),
            new Repuesto("SEN-030", "Sensor de temperatura", 62.40m, 120),
            new Repuesto("COR-040", "Correa de transmisión", 22.90m, 150),
            new Repuesto("VAL-050", "Válvula de expansión", 138.25m, 60),
            new Repuesto("CON-060", "Contactor trifásico", 87.10m, 90),
            new Repuesto("ACE-070", "Aceite lubricante (galón)", 31.60m, 200),
        }.ToDictionary(r => r.Codigo);

        var ordenes = new List<OrdenTrabajo>();

        // Orden ya cerrada: fecha de creación dentro del mes indicado (0 = actual) y cierre unas horas después,
        // sin salir del mes ni pasar de «ahora».
        void Cerrada(string serie, TipoOrden tipo, string descripcion, int mesesAtras, double fraccion, string tecnico,
            decimal horas, decimal? temperatura, params Linea[] lineas)
        {
            var (inicioMes, topeMes) = LimitesDelMes(ahora, mesesAtras);
            var creada = inicioMes + (topeMes - inicioMes) * fraccion;
            var cierre = Min(creada + TimeSpan.FromHours((double)horas + 1), topeMes);

            var equipo = equipos[serie];
            var orden = NuevaOrden(equipo, tipo, descripcion, creada, calculadora);
            orden.Asignar(tecnicos[tecnico], DateOnly.FromDateTime(creada));
            orden.Iniciar();
            orden.Cerrar(horas, lineas.Select(l => new LineaRepuesto(repuestos[l.Repuesto], l.Cantidad)).ToList(), temperatura, cierre);
            ordenes.Add(orden);
        }

        // Orden aún abierta: se define por antigüedad respecto a «ahora» para controlar si ya está vencida.
        void Abierta(string serie, TipoOrden tipo, string descripcion, double horasAtras, EstadoOrden estado, string? tecnico = null)
        {
            var creada = ahora - TimeSpan.FromHours(horasAtras);
            var orden = NuevaOrden(equipos[serie], tipo, descripcion, creada, calculadora);
            if (estado >= EstadoOrden.Asignada)
                orden.Asignar(tecnicos[tecnico!], DateOnly.FromDateTime(creada));
            if (estado >= EstadoOrden.EnProceso)
                orden.Iniciar();
            ordenes.Add(orden);
        }

        // Dos meses atrás
        Cerrada("AS-001", TipoOrden.Correctiva, "El ascensor se detiene entre pisos", 2, 0.10, "ana", 3.5m, null, new Linea("CON-060", 1));
        Cerrada("AC-002", TipoOrden.Correctiva, "No enfría el restaurante", 2, 0.15, "luis", 2m, null, new Linea("CAP-020", 2));
        Cerrada("CF-001", TipoOrden.Preventiva, "Revisión mensual de la cámara", 2, 0.20, "carlos", 1.5m, -20m, new Linea("SEN-030", 1));
        Cerrada("AC-003", TipoOrden.Correctiva, "Fuga de agua en la unidad", 2, 0.35, "luis", 1.5m, null);
        Cerrada("CA-002", TipoOrden.Correctiva, "La caldera no enciende", 2, 0.40, "carlos", 4m, null, new Linea("VAL-050", 1), new Linea("CON-060", 1));
        Cerrada("PE-001", TipoOrden.Preventiva, "Cambio de aceite y filtros", 2, 0.50, "ana", 2.5m, null, new Linea("ACE-070", 3), new Linea("FIL-001", 2));
        Cerrada("AS-003", TipoOrden.Preventiva, "Inspección mensual del ascensor", 2, 0.60, "ana", 2m, null);
        Cerrada("AS-001", TipoOrden.Correctiva, "Puertas no cierran del todo", 2, 0.80, "carlos", 2.5m, null, new Linea("CON-060", 1));

        // Mes anterior
        Cerrada("AS-001", TipoOrden.Correctiva, "Ruido en el motor de tracción", 1, 0.05, "ana", 5m, null, new Linea("COR-040", 2));
        Cerrada("AC-003", TipoOrden.Correctiva, "Compresor sin arranque", 1, 0.10, "luis", 6m, null, new Linea("CMP-010", 1), new Linea("CAP-020", 1));
        Cerrada("CF-002", TipoOrden.Correctiva, "Temperatura inestable", 1, 0.20, "luis", 3m, 2m, new Linea("SEN-030", 1));
        Cerrada("CA-002", TipoOrden.Correctiva, "Presión baja en la caldera", 1, 0.30, "carlos", 3.5m, null, new Linea("VAL-050", 1));
        Cerrada("AC-001", TipoOrden.Preventiva, "Limpieza y cambio de filtros", 1, 0.40, "marta", 1m, null, new Linea("FIL-001", 4));
        Cerrada("CF-003", TipoOrden.Preventiva, "Revisión mensual de la cámara", 1, 0.55, "carlos", 1.5m, -18m, new Linea("SEN-030", 1));
        Cerrada("AC-003", TipoOrden.Correctiva, "Vuelve a gotear la unidad", 1, 0.70, "luis", 2m, null, new Linea("COR-040", 1));
        Cerrada("PE-002", TipoOrden.Correctiva, "No arranca en la prueba semanal", 1, 0.85, "carlos", 4m, null, new Linea("CAP-020", 2), new Linea("ACE-070", 2));

        // Mes actual
        Cerrada("AS-001", TipoOrden.Correctiva, "Falla en el panel de botones", 0, 0.05, "ana", 3m, null, new Linea("CON-060", 2));
        Cerrada("AC-001", TipoOrden.Correctiva, "Ruido fuerte en el lobby", 0, 0.10, "luis", 2m, null, new Linea("COR-040", 1));
        Cerrada("CA-001", TipoOrden.Preventiva, "Mantenimiento semestral de la caldera", 0, 0.15, "ana", 4.5m, null, new Linea("VAL-050", 1), new Linea("ACE-070", 1));
        Cerrada("CF-001", TipoOrden.Correctiva, "Alarma de temperatura", 0, 0.25, "marta", 2.5m, -19m, new Linea("SEN-030", 2));
        Cerrada("AC-003", TipoOrden.Correctiva, "Sin enfriamiento en el salón", 0, 0.30, "luis", 3m, null, new Linea("CMP-010", 1));
        Cerrada("AC-004", TipoOrden.Preventiva, "Revisión trimestral", 0, 0.40, "luis", 1m, null, new Linea("FIL-001", 3));

        // Pendientes (algunas ya vencidas según su SLA)
        Abierta("CA-003", TipoOrden.Correctiva, "Fuga de gas en la caldera del spa", 30, EstadoOrden.Abierta);
        Abierta("AS-002", TipoOrden.Correctiva, "Vibración al subir", 40, EstadoOrden.Asignada, "carlos");
        Abierta("CF-003", TipoOrden.Correctiva, "Temperatura sobre el rango", 50, EstadoOrden.EnProceso, "ana");
        Abierta("AC-002", TipoOrden.Correctiva, "Termostato dañado", 200, EstadoOrden.Asignada, "luis");
        Abierta("PE-001", TipoOrden.Preventiva, "Revisión de baterías", 5, EstadoOrden.Abierta);
        Abierta("AC-004", TipoOrden.Correctiva, "Control remoto sin respuesta", 2, EstadoOrden.Abierta);
        Abierta("AS-003", TipoOrden.Preventiva, "Inspección mensual", 10, EstadoOrden.EnProceso, "ana");
        Abierta("CA-001", TipoOrden.Correctiva, "Pérdida de presión", 1, EstadoOrden.Asignada, "carlos");

        contexto.AddRange(equipos.Values);
        contexto.AddRange(tecnicos.Values);
        contexto.AddRange(repuestos.Values);
        contexto.AddRange(ordenes);
    }

    private static DateTime Min(DateTime a, DateTime b) => a < b ? a : b;

    private static OrdenTrabajo NuevaOrden(Equipo equipo, TipoOrden tipo, string descripcion, DateTime creada, CalculadoraPrioridad calculadora) =>
        new(equipo, tipo, descripcion, calculadora.Calcular(equipo, equipo.Hotel!.TipoContrato), creada);

    /// <returns>Inicio del mes y el último instante utilizable: fin del mes, o «ahora» si es el mes en curso.</returns>
    private static (DateTime Inicio, DateTime Tope) LimitesDelMes(DateTime ahora, int mesesAtras)
    {
        var inicio = new DateTime(ahora.Year, ahora.Month, 1).AddMonths(-mesesAtras);
        var fin = inicio.AddMonths(1).AddTicks(-1);
        return (inicio, mesesAtras == 0 ? ahora : fin);
    }
}
