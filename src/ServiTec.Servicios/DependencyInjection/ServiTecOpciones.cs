namespace ServiTec.Servicios.DependencyInjection;

public sealed class ServiTecOpciones
{
    public required string CadenaConexion { get; init; }

    /// <summary>Archivo donde el notificador simulado deja constancia de los correos "enviados" a los hoteles.</summary>
    public required string RutaRegistroNotificaciones { get; init; }
}
