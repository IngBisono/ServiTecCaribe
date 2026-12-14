using Microsoft.EntityFrameworkCore;
using ServiTec.Dominio.Equipos;
using ServiTec.Dominio.Hoteles;
using ServiTec.Dominio.Inventario;
using ServiTec.Dominio.Ordenes;
using ServiTec.Dominio.Tecnicos;

namespace ServiTec.Servicios.Datos;

internal sealed class ServiTecDbContext(DbContextOptions<ServiTecDbContext> opciones) : DbContext(opciones)
{
    public DbSet<Hotel> Hoteles => Set<Hotel>();
    public DbSet<Equipo> Equipos => Set<Equipo>();
    public DbSet<Tecnico> Tecnicos => Set<Tecnico>();
    public DbSet<Repuesto> Repuestos => Set<Repuesto>();
    public DbSet<OrdenTrabajo> Ordenes => Set<OrdenTrabajo>();
    public DbSet<RepuestoUsado> RepuestosUsados => Set<RepuestoUsado>();

    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ServiTecDbContext).Assembly);
}
