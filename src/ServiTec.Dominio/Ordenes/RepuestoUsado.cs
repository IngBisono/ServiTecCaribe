using ServiTec.Dominio.Comun;
using ServiTec.Dominio.Inventario;

namespace ServiTec.Dominio.Ordenes;

/// <summary>
/// Línea de repuesto consumida al cerrar una orden. Copia el costo unitario de ese momento para que
/// un cambio de precio posterior no altere el costo histórico del reporte mensual.
/// </summary>
public class RepuestoUsado
{
    private RepuestoUsado() { } // EF Core

    internal RepuestoUsado(Repuesto repuesto, int cantidad)
    {
        Validar.Que(cantidad > 0, "La cantidad de cada repuesto debe ser mayor que cero.");
        Repuesto = repuesto;
        RepuestoId = repuesto.Id;
        Cantidad = cantidad;
        CostoUnitario = repuesto.CostoUnitario;
    }

    public int Id { get; private set; }
    public int OrdenTrabajoId { get; private set; }
    public int RepuestoId { get; private set; }
    public Repuesto? Repuesto { get; private set; }
    public int Cantidad { get; private set; }
    public decimal CostoUnitario { get; private set; }

    public decimal Costo => Cantidad * CostoUnitario;
}
