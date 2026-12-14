using ServiTec.Dominio.Inventario;

namespace ServiTec.Dominio.Ordenes;

/// <summary>Repuesto y cantidad que el técnico indica al cerrar una orden.</summary>
public readonly record struct LineaRepuesto(Repuesto Repuesto, int Cantidad);
