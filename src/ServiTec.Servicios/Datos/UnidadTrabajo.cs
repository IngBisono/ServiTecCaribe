using Microsoft.EntityFrameworkCore;

namespace ServiTec.Servicios.Datos;

/// <summary>
/// Dueña de UN DbContext de vida corta. Los *CD reciben ese mismo contexto, así que todo lo que
/// cargan y modifican se confirma junto en <see cref="GuardarAsync"/>.
/// </summary>
internal sealed class UnidadTrabajo : IUnidadTrabajo
{
    private readonly ServiTecDbContext _contexto;

    public UnidadTrabajo(ServiTecDbContext contexto)
    {
        _contexto = contexto;
        Ordenes = new OrdenesCD(contexto);
        Equipos = new EquiposCD(contexto);
        Hoteles = new HotelesCD(contexto);
        Tecnicos = new TecnicosCD(contexto);
        Repuestos = new RepuestosCD(contexto);
    }

    public IOrdenesCD Ordenes { get; }
    public IEquiposCD Equipos { get; }
    public IHotelesCD Hoteles { get; }
    public ITecnicosCD Tecnicos { get; }
    public IRepuestosCD Repuestos { get; }

    public Task GuardarAsync(CancellationToken ct) => _contexto.SaveChangesAsync(ct);

    public ValueTask DisposeAsync() => _contexto.DisposeAsync();
}

internal sealed class UnidadTrabajoFactory(IDbContextFactory<ServiTecDbContext> fabricaContextos) : IUnidadTrabajoFactory
{
    public IUnidadTrabajo Crear() => new UnidadTrabajo(fabricaContextos.CreateDbContext());
}
