using ServiTec.Dominio.Comun;

namespace ServiTec.Dominio.Tecnicos;

public class Tecnico
{
    private Tecnico() { } // EF Core

    public Tecnico(string nombre, DateOnly? certificacionVenceEl = null)
    {
        Nombre = Validar.TextoObligatorio(nombre, "El nombre del técnico");
        CertificacionVenceEl = certificacionVenceEl;
    }

    public int Id { get; private set; }
    public string Nombre { get; private set; } = string.Empty;

    /// <summary>El relato habla de «certificación vigente» en singular: una sola fecha por técnico.</summary>
    public DateOnly? CertificacionVenceEl { get; private set; }

    public bool TieneCertificacionVigente(DateOnly hoy) => CertificacionVenceEl >= hoy;

    public void RenovarCertificacion(DateOnly venceEl)
    {
        Validar.Que(CertificacionVenceEl is null || venceEl > CertificacionVenceEl,
            "La nueva fecha de vencimiento debe ser posterior a la actual.");
        CertificacionVenceEl = venceEl;
    }
}
