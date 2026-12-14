using ServiTec.Dominio.Ordenes;

namespace ServiTec.Presentacion.ViewModels;

/// <summary>Opción del filtro de estado; <c>Estado</c> nulo significa "Todas".</summary>
public sealed record OpcionFiltroEstado(string Etiqueta, EstadoOrden? Estado);
