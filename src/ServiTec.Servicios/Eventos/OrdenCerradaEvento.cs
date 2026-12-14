namespace ServiTec.Servicios.Eventos;

public sealed record OrdenCerradaEvento(
    int OrdenId,
    string Hotel,
    string EmailHotel,
    string Equipo,
    DateTime FechaCierre,
    decimal HorasTrabajadas,
    decimal CostoRepuestos);
