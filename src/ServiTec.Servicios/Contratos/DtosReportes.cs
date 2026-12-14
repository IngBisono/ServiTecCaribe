using ServiTec.Dominio.Ordenes;

namespace ServiTec.Servicios.Contratos;

public sealed record HorasPorTecnicoDto(string Tecnico, decimal Horas);

public sealed record EquipoConFallasDto(int EquipoId, string Hotel, string Equipo, int Fallas);

public sealed record CostoRepuestosHotelDto(string Hotel, decimal Costo);

public sealed record OrdenVencidaDto(
    int OrdenId,
    string Hotel,
    string Equipo,
    Prioridad Prioridad,
    DateTime FechaLimite,
    double HorasDeAtraso);
