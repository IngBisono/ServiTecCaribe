namespace ServiTec.Dominio.Ordenes;

/// <summary>Plazo máximo de atención según la prioridad. Una orden no cerrada que lo supera está vencida.</summary>
public static class PoliticaSla
{
    public static TimeSpan PlazoPara(Prioridad prioridad) => prioridad switch
    {
        Prioridad.Critica => TimeSpan.FromHours(4),
        Prioridad.Alta => TimeSpan.FromHours(24),
        Prioridad.Media => TimeSpan.FromHours(72),
        Prioridad.Baja => TimeSpan.FromDays(7),
        _ => throw new ArgumentOutOfRangeException(nameof(prioridad), prioridad, "Prioridad sin plazo definido.")
    };
}
