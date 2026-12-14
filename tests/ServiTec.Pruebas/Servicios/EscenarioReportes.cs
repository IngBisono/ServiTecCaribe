using ServiTec.Dominio.Equipos;
using ServiTec.Dominio.Hoteles;
using ServiTec.Dominio.Inventario;
using ServiTec.Dominio.Ordenes;
using ServiTec.Dominio.Tecnicos;

namespace ServiTec.Pruebas.Servicios;

/// <summary>
/// Datos controlados para noviembre de 2026 (con «ahora» = 13/12/2026 10:00). Incluye órdenes que caen justo
/// fuera del período para comprobar que los límites son [1 nov, 1 dic).
/// </summary>
internal static class EscenarioReportes
{
    public const int Anio = 2026;
    public const int Mes = 11;

    public static async Task CargarAsync(EntornoServicios entorno)
    {
        var hoy = new DateOnly(2026, 12, 13);
        var instalacion = new DateOnly(2025, 1, 15);
        var h1 = new Hotel("Hotel Uno", "uno@hotel.example", TipoContrato.Premium);
        var h2 = new Hotel("Hotel Dos", "dos@hotel.example", TipoContrato.Basico);
        var aire1 = new AireAcondicionado(h1, "AC-1", "Carrier", "Lobby", instalacion, hoy);
        var caldera1 = new Caldera(h1, "CA-1", "Bosch", "Sótano", instalacion, hoy);
        var aire2 = new AireAcondicionado(h2, "AC-2", "Trane", "Salón", instalacion, hoy);
        var ana = new Tecnico("Ana", hoy.AddYears(1));
        var luis = new Tecnico("Luis");
        var r1 = new Repuesto("R-1", "Filtro", 10.10m, 1000);
        var r2 = new Repuesto("R-2", "Correa", 0.35m, 1000);

        static DateTime Fecha(int mes, int dia, int hora = 12, int min = 0) => new(2026, mes, dia, hora, min, 0);

        OrdenTrabajo Cerrada(Equipo equipo, TipoOrden tipo, DateTime creada, DateTime cerrada, Tecnico tecnico, decimal horas,
            params LineaRepuesto[] lineas)
        {
            var orden = new OrdenTrabajo(equipo, tipo, "Trabajo de prueba", Prioridad.Media, creada);
            orden.Asignar(tecnico, DateOnly.FromDateTime(creada));
            orden.Iniciar();
            orden.Cerrar(horas, lineas, null, cerrada);
            return orden;
        }

        var ordenes = new[]
        {
            Cerrada(aire1, TipoOrden.Correctiva, Fecha(11, 5), Fecha(11, 6), ana, 2.5m, new LineaRepuesto(r1, 3), new LineaRepuesto(r2, 10)),
            Cerrada(caldera1, TipoOrden.Correctiva, Fecha(11, 10), Fecha(11, 10, 18), ana, 1.25m, new LineaRepuesto(r1, 1)),
            Cerrada(aire2, TipoOrden.Correctiva, Fecha(11, 12), Fecha(11, 12, 16), luis, 4m, new LineaRepuesto(r1, 2)),
            // Creada en noviembre pero cerrada en diciembre: es falla de noviembre, pero sus horas y repuestos no.
            Cerrada(aire1, TipoOrden.Correctiva, Fecha(11, 20), Fecha(12, 2), ana, 8m, new LineaRepuesto(r1, 5)),
            // Preventiva: cuenta horas, no es falla.
            Cerrada(aire1, TipoOrden.Preventiva, Fecha(11, 15), Fecha(11, 16), luis, 1m),
            // Cerrada exactamente a las 00:00 del 1 de noviembre (límite inclusivo); creada en octubre: no es falla de noviembre.
            Cerrada(aire1, TipoOrden.Correctiva, Fecha(10, 31, 23), Fecha(11, 1, 0), ana, 0.75m, new LineaRepuesto(r1, 1)),
            // Cerrada exactamente a las 00:00 del 1 de diciembre (límite exclusivo): sale del período de noviembre.
            Cerrada(caldera1, TipoOrden.Correctiva, Fecha(11, 30), Fecha(12, 1, 0), ana, 6m, new LineaRepuesto(r1, 100)),
            // Abiertas: cuentan como fallas y, al estar vencidas, aparecen en ese reporte.
            new OrdenTrabajo(aire2, TipoOrden.Correctiva, "Sin enfriamiento", Prioridad.Baja, Fecha(11, 12, 10)),
            new OrdenTrabajo(aire1, TipoOrden.Correctiva, "Ruido fuerte", Prioridad.Alta, Fecha(11, 25, 8)),
            // Dentro de plazo al momento «ahora»: no es vencida.
            new OrdenTrabajo(aire1, TipoOrden.Correctiva, "Fuga leve", Prioridad.Alta, Fecha(12, 13, 9)),
        };

        await entorno.GuardarAsync(c => c.AddRange(ordenes));
    }
}
