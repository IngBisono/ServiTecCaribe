namespace ServiTec.Dominio.Ordenes;

/// <summary>
/// Cuatro estados lineales. Se controlan con métodos guardianes en <see cref="OrdenTrabajo"/>;
/// el patrón State sería sobreingeniería para un flujo sin ramas ni comportamiento por estado.
/// </summary>
public enum EstadoOrden
{
    Abierta,
    Asignada,
    EnProceso,
    Cerrada
}
