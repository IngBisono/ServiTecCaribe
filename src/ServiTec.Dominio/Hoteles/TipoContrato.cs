namespace ServiTec.Dominio.Hoteles;

/// <summary>
/// Enum y no jerarquía: el contrato no tiene comportamiento propio. Sus efectos viven en las
/// reglas de prioridad, así que eliminar un contrato solo quita este valor y las reglas que lo usan.
/// </summary>
public enum TipoContrato
{
    Basico,
    Premium,
    GarantiaFabrica
}
