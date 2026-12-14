using ServiTec.Dominio.Hoteles;
using ServiTec.Dominio.Ordenes;

namespace ServiTec.Servicios.Contratos;

// DTOs inmutables: lo único que la interfaz gráfica (o una app móvil) conoce de los datos.
// Ninguno expone entidades de dominio ni de EF Core.

public sealed record HotelDto(int Id, string Nombre, TipoContrato Contrato);

public sealed record EquipoDto(
    int Id,
    int HotelId,
    string Tipo,
    string NumeroSerie,
    string Marca,
    string Ubicacion,
    DateOnly FechaInstalacion,
    DateOnly? UltimoMantenimiento,
    DateOnly ProximoMantenimiento,
    bool EsTrasladable,
    bool EnTaller,
    bool RequiereCertificacion,
    bool RegistraTemperatura);

public sealed record TecnicoDto(int Id, string Nombre, DateOnly? CertificacionVenceEl, bool CertificacionVigente);

public sealed record RepuestoDto(int Id, string Codigo, string Nombre, decimal CostoUnitario, int Stock);

public sealed record OrdenResumenDto(
    int Id,
    string Hotel,
    int EquipoId,
    string Equipo,
    TipoOrden Tipo,
    string Descripcion,
    EstadoOrden Estado,
    Prioridad Prioridad,
    DateTime FechaCreacion,
    DateTime FechaLimite,
    string? Tecnico,
    bool Vencida,
    bool RegistraTemperatura);

public sealed record NuevaOrdenDto(int EquipoId, TipoOrden Tipo, string Descripcion);

public sealed record RepuestoCantidadDto(int RepuestoId, int Cantidad);

public sealed record CierreOrdenDto(
    int OrdenId,
    decimal HorasTrabajadas,
    IReadOnlyList<RepuestoCantidadDto> Repuestos,
    decimal? Temperatura);
