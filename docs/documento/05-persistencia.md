# 5. Persistencia con EF Core, SQLite y ADO.NET (Bloque D)

## 5.1 DbContext y relaciones

`ServiTecDbContext` (`Servicios/Datos/ServiTecDbContext.cs`, `internal sealed`) expone seis `DbSet` y carga la configuración de cada entidad desde el ensamblado:

```csharp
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
```

| Relación | Configuración (en `Datos/Configuraciones/`) | Borrado |
|---|---|---|
| Hotel 1–N Equipo | `EquipoConfiguration`: `HasOne(e => e.Hotel).WithMany().HasForeignKey(e => e.HotelId)` | `Restrict` |
| Equipo 1–N OrdenTrabajo | `OrdenTrabajoConfiguration`: `HasOne(o => o.Equipo)...HasForeignKey(o => o.EquipoId)` | `Restrict` |
| Tecnico 1–N OrdenTrabajo (opcional) | `HasOne(o => o.Tecnico)...HasForeignKey(o => o.TecnicoId).IsRequired(false)` | `Restrict` |
| OrdenTrabajo 1–N RepuestoUsado | `HasMany(o => o.RepuestosUsados).WithOne().HasForeignKey(r => r.OrdenTrabajoId)`; acceso por el campo privado `_repuestosUsados` | `Cascade` (las líneas no existen sin su orden) |
| RepuestoUsado N–1 Repuesto | `RepuestoUsadoConfiguration`: `HasOne(r => r.Repuesto)...HasForeignKey(r => r.RepuestoId)` | `Restrict` |

`Restrict` en todo salvo las líneas de la orden: un hotel, equipo, técnico o repuesto con historial no se borra por accidente. Los enums (`Estado`, `Tipo`, `Prioridad`, `TipoContrato`) se guardan como texto con `HasConversion<string>()`: legibles en la base y en el SQL de ADO.NET, y reordenar el enum no corrompe datos. Los importes usan `HasPrecision(18, 2)` (en SQL Server serían `decimal(18,2)` exactos).

## 5.2 Jerarquía de equipos: TPH

```csharp
builder.HasDiscriminator<string>("TipoEquipo")
    .HasValue<AireAcondicionado>(nameof(AireAcondicionado))
    .HasValue<Caldera>(nameof(Caldera))
    .HasValue<Ascensor>(nameof(Ascensor))
    .HasValue<CamaraFrigorifica>(nameof(CamaraFrigorifica))
    .HasValue<PlantaElectrica>(nameof(PlantaElectrica));
```

Una sola tabla `Equipos` con la columna discriminadora `TipoEquipo`. Las columnas propias de subtipo (`EnTaller`, `TemperaturaMinima`, `TemperaturaMaxima`, `HorasUsoDiario`) son nulables.

- **Por qué TPH y no TPT/TPC.** Los reportes y listados recorren todos los equipos (`Ordenes → Equipos → Hoteles`); con TPH es un `JOIN` a una tabla, con TPT serían `LEFT JOIN` a cinco. Un tipo nuevo es una sola migración que añade columnas nulables.
- **Costo.** Columnas nulas en la tabla compartida y sin `NOT NULL` en las propiedades de subtipo que, en el dominio, sí son obligatorias (por ejemplo, el rango de temperatura de `CamaraFrigorifica`). La garantía queda en el constructor del dominio, no en el esquema. Se detalla en ADR-2.

## 5.3 Migraciones

La base se crea con migraciones: `Datos/Migraciones/20261214023438_Inicial.cs` (más su `Designer` y `ServiTecDbContextModelSnapshot`), generada con `dotnet ef migrations add Inicial` sobre el proyecto Servicios. `DisenoDbContextFactory` (`IDesignTimeDbContextFactory`) solo la usa la herramienta `dotnet ef`. Al arrancar, `InicializadorBaseDatos` ejecuta `MigrateAsync()` y, si no hay hoteles, carga los datos de ejemplo (`DatosSemilla`: 3 hoteles, uno por contrato; 15 equipos; 4 técnicos, uno con certificación vencida; repuestos y órdenes en distintos estados y meses).

## 5.4 Preguntas del bloque

**¿Cuánto vive su DbContext y por qué?**
Una operación de servicio. `AddServiTec` registra `AddDbContextFactory<ServiTecDbContext>`; `UnidadTrabajoFactory.Crear()` obtiene un contexto nuevo y `UnidadTrabajo` lo libera con `await using` al terminar el método de servicio. Los reportes (`ReportesCD`, `ReportesAdoCD`) crean su propio contexto por llamada. El contexto no es seguro entre hilos y acumula en su seguimiento todo lo que carga; en una aplicación de escritorio con varias pantallas y comandos asíncronos, un contexto compartido (o uno por ventana) mantendría datos obsoletos y mezclaría cambios de operaciones distintas en un mismo `SaveChanges`. Un contexto por operación convierte cada operación en una transacción pequeña y obliga a releer el estado de la base. El costo (crear un contexto es barato porque el modelo se cachea) es insignificante frente a lo que evita. Ninguna ventana ni ViewModel ve un `DbContext`: es `internal`.

**¿Qué consultas son de solo lectura y cómo lo refleja el código?**
Todos los listados y reportes: `OrdenesCD.ListarAsync`, `EquiposCD.ListarPorHotelAsync`, `HotelesCD.ListarAsync`, `TecnicosCD.ListarAsync`, `RepuestosCD.ListarAsync` y los cuatro reportes de `ReportesCD` usan `AsNoTracking()` y proyectan a DTOs (records inmutables) o a filas simples; el tipo de retorno es `IReadOnlyList<…Dto>`. Las consultas de escritura devuelven entidades con seguimiento (`ObtenerAsync`, `ObtenerConEquipoAsync`, `ObtenerParaCerrarAsync`, `ObtenerPorIdsAsync`) para que el dominio las modifique y `GuardarAsync` las confirme. La diferencia se lee en el contrato `Interfaces.cs`: los métodos que devuelven DTO son de lectura; los que devuelven entidades, de escritura.

**¿Qué capa es la única que conoce EF Core?**
`ServiTec.Servicios`. Solo su `.csproj` referencia `Microsoft.EntityFrameworkCore.Sqlite`; el `DbContext`, las configuraciones y los `*CD` son `internal`, y `Wpf` solo invoca `AddServiTec`.

## 5.5 Comparación: EF Core frente a ADO.NET — «costo de repuestos por hotel»

### Versión EF Core (`ReportesCD`)

```csharp
internal static IQueryable<FilaCosto> ConsultaCostoRepuestosPorHotel(ServiTecDbContext contexto, DateTime desde, DateTime hasta) =>
    contexto.Ordenes.AsNoTracking()
        .Where(o => o.Estado == EstadoOrden.Cerrada && o.FechaCierre >= desde && o.FechaCierre < hasta)
        .SelectMany(o => o.RepuestosUsados, (o, ru) => new
        {
            HotelId = o.Equipo!.HotelId,
            Hotel = o.Equipo.Hotel!.Nombre,
            ru.Cantidad,
            ru.CostoUnitario
        })
        .GroupBy(x => new { x.HotelId, x.Hotel })
        .Select(g => new FilaCosto { HotelId = g.Key.HotelId, Hotel = g.Key.Hotel,
                                     Costo = g.Sum(x => (double)x.Cantidad * (double)x.CostoUnitario) })
        .OrderByDescending(f => f.Costo).ThenBy(f => f.Hotel);

public async Task<IReadOnlyList<CostoRepuestosHotelDto>> CostoRepuestosPorHotelAsync(DateTime desde, DateTime hasta, CancellationToken ct)
{
    await using var contexto = await fabrica.CreateDbContextAsync(ct);
    var filas = await ConsultaCostoRepuestosPorHotel(contexto, desde, hasta).ToListAsync(ct);
    return filas.Select(f => new CostoRepuestosHotelDto(f.Hotel, Redondear(f.Costo))).ToList();
}
```

### Versión ADO.NET (`ReportesAdoCD`)

```csharp
internal const string SqlCostoRepuestosPorHotel = """
    SELECT h.Nombre AS Hotel, SUM(ru.Cantidad * CAST(ru.CostoUnitario AS REAL)) AS Costo
    FROM Ordenes o
    INNER JOIN RepuestosUsados ru ON ru.OrdenTrabajoId = o.Id
    INNER JOIN Equipos e ON e.Id = o.EquipoId
    INNER JOIN Hoteles h ON h.Id = e.HotelId
    WHERE o.Estado = @cerrada AND o.FechaCierre >= @desde AND o.FechaCierre < @hasta
    GROUP BY h.Id, h.Nombre
    ORDER BY Costo DESC, h.Nombre
    """;

public async Task<IReadOnlyList<CostoRepuestosHotelDto>> CostoRepuestosPorHotelAsync(DateTime desde, DateTime hasta, CancellationToken ct)
{
    await using var contexto = await fabrica.CreateDbContextAsync(ct);
    await contexto.Database.OpenConnectionAsync(ct);
    var conexion = (SqliteConnection)contexto.Database.GetDbConnection();

    await using var comando = new SqliteCommand(SqlCostoRepuestosPorHotel, conexion);
    comando.Parameters.AddWithValue("@cerrada", nameof(EstadoOrden.Cerrada));
    comando.Parameters.AddWithValue("@desde", desde);
    comando.Parameters.AddWithValue("@hasta", hasta);

    var resultado = new List<CostoRepuestosHotelDto>();
    await using var lector = await comando.ExecuteReaderAsync(ct);
    while (await lector.ReadAsync(ct))
        resultado.Add(new CostoRepuestosHotelDto(lector.GetString(0), ReportesCD.Redondear(lector.GetDouble(1))));
    return resultado;
}
```

La conexión sale de un contexto creado con la fábrica, no de una cadena aparte, para que ADO.NET lea exactamente la misma base y configuración que EF Core (incluida la base en memoria de las pruebas). `ReporteServiceTests` comprueba que ambas versiones devuelven el mismo resultado.

### Hallazgo sobre `decimal` (verificado en `DecimalSqliteTests`)

El proveedor SQLite guarda `decimal` como `TEXT`. `OrderBy`, `Max` y `Min` sobre `decimal` lanzan `NotSupportedException`, lo que impide ordenar los hoteles por su total. En EF Core 9 `Sum` sí se traduce, pero con funciones propias de EF (`ef_sum`, `ef_multiply`) que no existen para ADO.NET puro. La decisión fue convertir a `double` dentro de la consulta (`CAST(... AS REAL)`), de modo que SQLite sume y ordene de forma nativa, y redondear a 2 decimales al convertir de vuelta a `decimal`. Costo declarado: la suma es en coma flotante binaria; con importes de centavos y totales mensuales el error es muy inferior a 0,005 y el redondeo final lo absorbe. En SQL Server se podría quitar el `(double)`.

### Tabla comparativa

| Criterio | EF Core (`ReportesCD`) | ADO.NET (`ReportesAdoCD`) |
|---|---|---|
| SQL ejecutado | Generado: filtro, 3 `JOIN`, `GROUP BY`, `SUM`, `ORDER BY` | El mismo, escrito a mano |
| Seguridad de tipos | Comprobada al compilar (`o.Estado == EstadoOrden.Cerrada`); renombrar una propiedad rompe la compilación | Cadenas SQL y ordinales (`GetString(0)`, `GetDouble(1)`); un renombrado de columna falla en ejecución |
| Parámetros | Automáticos (no hay concatenación) | Manuales con `AddWithValue`; olvidar uno o concatenar abre inyección SQL |
| Proveedor | Cambia en `AddServiTec` (`UseSqlite` → `UseSqlServer`); el LINQ no cambia | Atado a `SqliteConnection`/`SqliteCommand` y al dialecto (`CAST AS REAL`, orden por alias); hay que reescribir clase y SQL |
| Mapeo de resultados | Proyección a objeto | Lector fila por fila, conversión manual |
| Verbosidad | Una consulta de 10 líneas, reutilizable (`IQueryable`) | SQL + conexión + comando + lector |
| Control del SQL | Indirecto; se verifica con `ToQueryString()` (la prueba `SqlReportesTests` lo hace) | Total: hints, CTE, funciones de ventana, procedimientos almacenados |
| Rendimiento | Equivalente en este reporte: mismo SQL; sobrecosto de traducción de la expresión, cacheada | Ligeramente menor sobrecosto por llamada |
| Prueba | Con SQLite en memoria, proveedor real | Igual; ambas pasan la misma prueba de equivalencia |

### Conclusión: cuál mantener y cuándo usaría la otra

**Mantengo EF Core.** Con el mismo SQL y rendimiento equivalente, EF Core es el que absorbe los dos cambios anunciados que tocan la base: la migración a SQL Server cambia una línea de registro (más regenerar migraciones) en lugar de reescribir cada consulta, y un tipo de equipo nuevo se refleja en el modelo sin tocar el reporte. ADO.NET exige mantener el SQL a mano y quedaría con la dependencia de `SqliteConnection`: al migrar sería la primera clase en romperse.

**Usaría ADO.NET** (o SQL escrito a mano de otra forma) en tres casos concretos: (1) un reporte que EF Core no pueda expresar o traduzca de forma eficiente, por ejemplo con funciones de ventana, CTE recursivas o procedimientos almacenados de SQL Server, si la medición mostrara un problema; (2) cargas masivas (importar el histórico de las hojas de cálculo) donde el sobrecosto por fila del seguimiento de cambios importa; (3) un reporte que corra contra una réplica de solo lectura sin pasar por el modelo. En todos los casos lo dejaría detrás de la misma interfaz (`IReportesAdoCD` ya existe) para que el servicio no se entere.

La versión ADO.NET se conserva como comparación: `IReporteService.CostoRepuestosPorHotelAdoAsync` la expone y `ReportesViewModel` (`CostoRepuestosAdo`) la muestra en una segunda tabla de la vista de reportes junto a la de EF Core. Si el reporte pasara a producción, la versión que atiende el negocio sería la de `ReportesCD` y la de ADO.NET se retiraría.

<div style="page-break-after: always"></div>
