using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace ServiTec.Servicios.Datos;

/// <summary>Solo la usa <c>dotnet ef</c> para generar migraciones; la aplicación crea el contexto con IDbContextFactory.</summary>
internal sealed class DisenoDbContextFactory : IDesignTimeDbContextFactory<ServiTecDbContext>
{
    public ServiTecDbContext CreateDbContext(string[] args)
    {
        var opciones = new DbContextOptionsBuilder<ServiTecDbContext>()
            .UseSqlite("Data Source=servitec-diseno.db")
            .Options;
        return new ServiTecDbContext(opciones);
    }
}
