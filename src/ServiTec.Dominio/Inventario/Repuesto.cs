using ServiTec.Dominio.Comun;

namespace ServiTec.Dominio.Inventario;

public class Repuesto
{
    private Repuesto() { } // EF Core

    public Repuesto(string codigo, string nombre, decimal costoUnitario, int stock)
    {
        Codigo = Validar.TextoObligatorio(codigo, "El código del repuesto");
        Nombre = Validar.TextoObligatorio(nombre, "El nombre del repuesto");
        Validar.Que(costoUnitario > 0, "El costo unitario debe ser mayor que cero.");
        Validar.Que(stock >= 0, "El stock no puede ser negativo.");
        CostoUnitario = costoUnitario;
        Stock = stock;
    }

    public int Id { get; private set; }
    public string Codigo { get; private set; } = string.Empty;
    public string Nombre { get; private set; } = string.Empty;
    public decimal CostoUnitario { get; private set; }
    public int Stock { get; private set; }

    public bool HayStockPara(int cantidad) => cantidad <= Stock;

    public void Descontar(int cantidad)
    {
        Validar.Que(cantidad > 0, "La cantidad a descontar debe ser mayor que cero.");
        Validar.Que(HayStockPara(cantidad), $"Stock insuficiente de {Nombre}: hay {Stock}, se piden {cantidad}.");
        Stock -= cantidad;
    }
}
