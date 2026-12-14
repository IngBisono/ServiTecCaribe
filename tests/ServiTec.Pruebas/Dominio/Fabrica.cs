using ServiTec.Dominio.Equipos;
using ServiTec.Dominio.Hoteles;
using ServiTec.Dominio.Inventario;
using ServiTec.Dominio.Ordenes;
using ServiTec.Dominio.Tecnicos;

namespace ServiTec.Pruebas.Dominio;

/// <summary>Crea objetos de dominio válidos para que cada prueba solo declare lo que le importa.</summary>
internal static class Fabrica
{
    public static readonly DateOnly Hoy = new(2026, 12, 13);
    public static readonly DateTime Ahora = new(2026, 12, 13, 10, 0, 0);
    public static readonly DateOnly Instalacion = new(2025, 1, 15);

    public static Hotel Hotel(TipoContrato contrato = TipoContrato.Premium) =>
        new("Hotel Arena Blanca", "mantenimiento@arenablanca.do", contrato);

    public static AireAcondicionado Aire(Hotel? hotel = null) =>
        new(hotel ?? Hotel(), "AC-001", "Carrier", "Lobby", Instalacion, Hoy);

    public static Caldera Caldera(Hotel? hotel = null) =>
        new(hotel ?? Hotel(), "CA-001", "Bosch", "Sótano", Instalacion, Hoy);

    public static Ascensor Ascensor(Hotel? hotel = null) =>
        new(hotel ?? Hotel(), "AS-001", "Otis", "Torre A", Instalacion, Hoy);

    public static CamaraFrigorifica Camara(Hotel? hotel = null) =>
        new(hotel ?? Hotel(), "CF-001", "Daikin", "Cocina", Instalacion, Hoy, -22m, -18m);

    public static PlantaElectrica Planta(decimal horasUsoDiario = 5m, Hotel? hotel = null) =>
        new(hotel ?? Hotel(), "PE-001", "Caterpillar", "Patio", Instalacion, Hoy, horasUsoDiario);

    public static Tecnico TecnicoCertificado() => new("Ana Pérez", Hoy.AddMonths(6));
    public static Tecnico TecnicoSinCertificacion() => new("Luis Gómez");

    public static Repuesto Repuesto(int stock = 10, decimal costo = 25m) => new("FIL-01", "Filtro", costo, stock);

    public static OrdenTrabajo Orden(Equipo equipo, TipoOrden tipo = TipoOrden.Correctiva, Prioridad prioridad = Prioridad.Media) =>
        new(equipo, tipo, "No enfría", prioridad, Ahora);

    public static OrdenTrabajo OrdenEnProceso(Equipo equipo, TipoOrden tipo = TipoOrden.Correctiva)
    {
        var orden = Orden(equipo, tipo);
        orden.Asignar(TecnicoCertificado(), Hoy);
        orden.Iniciar();
        return orden;
    }
}
