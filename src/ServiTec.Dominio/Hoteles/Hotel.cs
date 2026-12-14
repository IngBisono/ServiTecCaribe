using ServiTec.Dominio.Comun;

namespace ServiTec.Dominio.Hoteles;

public class Hotel
{
    private Hotel() { } // EF Core

    public Hotel(string nombre, string email, TipoContrato tipoContrato)
    {
        Nombre = Validar.TextoObligatorio(nombre, "El nombre del hotel");
        Email = Validar.TextoObligatorio(email, "El correo del hotel");
        Validar.Que(Email.Contains('@'), "El correo del hotel no es válido.");
        TipoContrato = tipoContrato;
    }

    public int Id { get; private set; }
    public string Nombre { get; private set; } = string.Empty;
    public string Email { get; private set; } = string.Empty;
    public TipoContrato TipoContrato { get; private set; }
}
