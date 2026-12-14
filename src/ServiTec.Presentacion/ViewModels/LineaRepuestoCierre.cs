using ServiTec.Servicios.Contratos;

namespace ServiTec.Presentacion.ViewModels;

/// <summary>Repuesto y cantidad que el técnico declara al cerrar una orden.</summary>
public sealed record LineaRepuestoCierre(RepuestoDto Repuesto, int Cantidad);
