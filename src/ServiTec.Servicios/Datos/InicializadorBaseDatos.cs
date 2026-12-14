using Microsoft.EntityFrameworkCore;
using ServiTec.Servicios.Datos.Semilla;
using ServiTec.Servicios.DependencyInjection;

namespace ServiTec.Servicios.Datos;

internal sealed class InicializadorBaseDatos(IDbContextFactory<ServiTecDbContext> fabrica, TimeProvider tiempo) : IInicializadorBaseDatos
{
    public async Task InicializarAsync(CancellationToken ct = default)
    {
        await using var contexto = await fabrica.CreateDbContextAsync(ct);
        await contexto.Database.MigrateAsync(ct);

        if (await contexto.Hoteles.AnyAsync(ct))
            return;

        DatosSemilla.Sembrar(contexto, tiempo.GetLocalNow().DateTime);
        await contexto.SaveChangesAsync(ct);
    }
}
