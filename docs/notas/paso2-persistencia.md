# Paso 2 — Persistencia y servicios: notas

## 1. Decisión sobre el decimal

**Hallazgo (verificado con la base real en `DecimalSqliteTests`):**

- El proveedor SQLite guarda `decimal` como `TEXT` (`typeof(CostoUnitario)` = `text`).
- `OrderBy`, `Max`/`Min` sobre `decimal` lanzan `NotSupportedException` ("SQLite does not support expressions of type 'decimal' in ORDER BY clauses"). Eso incluye ordenar los hoteles por su total, que es lo que piden los reportes.
- Matiz: en EF Core 9 `Sum` sobre `decimal` **sí** se traduce, pero con funciones definidas por EF dentro de la conexión (`ef_sum`, `ef_multiply`). Esas funciones no existen para ADO.NET puro y, aun así, no resuelven el `ORDER BY` del total.

**Decisión:** convertir a `double` dentro de la consulta (`(double)x.Cantidad * (double)x.CostoUnitario`), de modo que SQLite use `CAST(... AS REAL)` y `SUM` nativos y pueda ordenar por el total. Al proyectar, el total se convierte a `decimal` y se redondea a 2 decimales (`ReportesCD.Redondear`). La misma expresión (`CAST(... AS REAL)`) se usa en la versión ADO.NET, por lo que ambas son equivalentes. No fue necesario `HasConversion<double>()`: el dominio y el esquema siguen con `decimal` (`HasPrecision`), y en SQL Server serían `decimal(18,2)` exactos.

**Costo declarado:** la suma se hace en coma flotante binaria; con importes de centavos y totales mensuales el error es muy inferior a 0,005 y el redondeo final lo absorbe. Con SQL Server se podría quitar el `(double)` y sumar `decimal` directamente.

## 2. SQL generado (`ToQueryString()`) de los reportes

### Horas por técnico
```sql
.param set @__desde_0 '2026-11-01 00:00:00'
.param set @__hasta_1 '2026-12-01 00:00:00'

SELECT "o"."TecnicoId", "t"."Nombre" AS "Tecnico", COALESCE(SUM(CAST(COALESCE("o"."HorasTrabajadas", '0.0') AS REAL)), 0.0) AS "Horas"
FROM "Ordenes" AS "o"
LEFT JOIN "Tecnicos" AS "t" ON "o"."TecnicoId" = "t"."Id"
WHERE "o"."Estado" = 'Cerrada' AND "o"."TecnicoId" IS NOT NULL AND "o"."FechaCierre" >= @__desde_0 AND "o"."FechaCierre" < @__hasta_1
GROUP BY "o"."TecnicoId", "t"."Nombre"
ORDER BY COALESCE(SUM(CAST(COALESCE("o"."HorasTrabajadas", '0.0') AS REAL)), 0.0) DESC, "t"."Nombre"
```

### Equipos con más fallas (top 10)
```sql
.param set @__desde_0 '2026-11-01 00:00:00'
.param set @__hasta_1 '2026-12-01 00:00:00'
.param set @__p_2 10

SELECT "o"."EquipoId", COUNT(*) AS "Fallas"
FROM "Ordenes" AS "o"
WHERE "o"."Tipo" = 'Correctiva' AND "o"."FechaCreacion" >= @__desde_0 AND "o"."FechaCreacion" < @__hasta_1
GROUP BY "o"."EquipoId"
ORDER BY COUNT(*) DESC, "o"."EquipoId"
LIMIT @__p_2
```

### Costo de repuestos por hotel (EF Core)
```sql
.param set @__desde_0 '2026-11-01 00:00:00'
.param set @__hasta_1 '2026-12-01 00:00:00'

SELECT "e"."HotelId", "h"."Nombre" AS "Hotel", COALESCE(SUM(CAST("r"."Cantidad" AS REAL) * CAST("r"."CostoUnitario" AS REAL)), 0.0) AS "Costo"
FROM "Ordenes" AS "o"
INNER JOIN "RepuestosUsados" AS "r" ON "o"."Id" = "r"."OrdenTrabajoId"
INNER JOIN "Equipos" AS "e" ON "o"."EquipoId" = "e"."Id"
INNER JOIN "Hoteles" AS "h" ON "e"."HotelId" = "h"."Id"
WHERE "o"."Estado" = 'Cerrada' AND "o"."FechaCierre" >= @__desde_0 AND "o"."FechaCierre" < @__hasta_1
GROUP BY "e"."HotelId", "h"."Nombre"
ORDER BY COALESCE(SUM(CAST("r"."Cantidad" AS REAL) * CAST("r"."CostoUnitario" AS REAL)), 0.0) DESC, "h"."Nombre"
```
La versión ADO.NET (`ReportesAdoCD.SqlCostoRepuestosPorHotel`) ejecuta la misma consulta escrita a mano con parámetros `@cerrada`, `@desde`, `@hasta`.

### Órdenes vencidas
```sql
.param set @__ahora_0 '2026-12-13 10:00:00'

SELECT "o"."Id", "h"."Nombre", "e"."Id", "e"."FechaInstalacion", "e"."HotelId", "e"."Marca", "e"."NumeroSerie", "e"."TipoEquipo", "e"."Ubicacion", "e"."UltimoMantenimiento", "e"."EnTaller", "e"."TemperaturaMaxima", "e"."TemperaturaMinima", "e"."HorasUsoDiario", "o"."Prioridad", "o"."FechaLimite"
FROM "Ordenes" AS "o"
INNER JOIN "Equipos" AS "e" ON "o"."EquipoId" = "e"."Id"
INNER JOIN "Hoteles" AS "h" ON "e"."HotelId" = "h"."Id"
WHERE "o"."Estado" <> 'Cerrada' AND "o"."FechaLimite" < @__ahora_0
ORDER BY "o"."FechaLimite", "o"."Id"
```

## 3. Qué corre en la base y qué en memoria

| Reporte | En la base (SQL) | En memoria |
|---|---|---|
| Horas por técnico | Filtro por estado y período, JOIN, GROUP BY, SUM, ORDER BY | Conversión `double` → `decimal` con redondeo a 2 decimales |
| Equipos con más fallas | Filtro, GROUP BY, COUNT, ORDER BY, LIMIT 10 | Segunda consulta acotada a los 10 equipos ya elegidos para obtener hotel y `NombreTipo` (lógica de dominio no traducible); se arma el texto "Caldera CA-001" |
| Costo de repuestos (EF) | Filtro, 3 JOIN, GROUP BY, SUM(Cantidad × Costo), ORDER BY | Conversión y redondeo del total ya agregado |
| Costo de repuestos (ADO) | Todo, escrito a mano | Conversión y redondeo del total ya agregado |
| Órdenes vencidas | Filtro (`Estado <> 'Cerrada' AND FechaLimite < ahora`), JOIN, ORDER BY | Se materializa el equipo de cada orden vencida para nombrarlo y se calcula `HorasDeAtraso = ahora - FechaLimite` |

Listados (no son reportes): `ListarAsync` de órdenes filtra, ordena, hace JOIN y calcula `Vencida` en SQL, pero materializa la fila del equipo para obtener el nombre legible y las capacidades (dominio). `EquiposCD.ListarPorHotelAsync` filtra por hotel en SQL y mapea en memoria porque `ProximoMantenimiento()` y `NombreTipo` son lógica de dominio; es aceptable por ser los equipos de un solo hotel.

Con 50 000 órdenes, los índices `Ordenes(Estado, FechaLimite)`, `Ordenes(FechaCierre)` y `Ordenes(Tipo, FechaCreacion)` cubren los filtros de vencidas, horas/costos y fallas respectivamente.

## 4. Vida del DbContext

`AddDbContextFactory` (fábrica singleton) y un contexto nuevo por operación de servicio, creado por `UnidadTrabajo` y liberado con `await using`; los reportes crean su propio contexto de solo lectura por llamada. Razones: `DbContext` no es seguro entre hilos y acumula en su seguimiento todo lo que carga; en una aplicación de escritorio con varias pantallas y comandos asíncronos, un contexto compartido (o uno por ventana) mantiene datos obsoletos y mezcla cambios de operaciones distintas en un mismo `SaveChanges`. Un contexto por operación hace que cada operación sea una transacción pequeña y que el estado vuelva a leerse de la base. El costo (crear un contexto es barato, el modelo se cachea) es insignificante frente a lo que evita.

## 5. Desviaciones y decisiones menores

- **Base en memoria de las pruebas:** en lugar de `Data Source=:memory:` con una `SqliteConnection` inyectada, se usa una base en memoria con nombre y caché compartida (`Mode=Memory;Cache=Shared`) más una conexión "ancla" abierta. Así `AddServiTec` se prueba tal cual está (con `UseSqlite(cadena)` y `IDbContextFactory`) y cada operación abre su propia conexión, como en producción.
- **ADO.NET:** la conexión sale de un contexto creado con la fábrica (no de la cadena aparte) para garantizar que ADO.NET lea la misma base y configuración que EF Core.
- **Servicios `Transient`:** no guardan estado; la app de escritorio no usa ámbitos de DI, y `Scoped` desde la raíz equivaldría a singleton sin ventaja.
- **`ILogger` opcional en `OrdenService`:** si la aplicación no registra logging, se usa `NullLogger`; evita forzar `AddLogging` y no pisa el que la app registre después.
- **Enums como texto** (`Estado`, `Tipo`, `Prioridad`, `TipoContrato`): legibles en la base y en el SQL de ADO.NET; no se rompen al reordenar el enum.
- **Clases `*CD` en DI:** solo `ReportesCD` y `ReportesAdoCD` se registran (abren su propio contexto). Las demás las construye `UnidadTrabajo` con el contexto de la operación, que es lo que garantiza una sola transacción.
- **Migración:** `Inicial` generada con `dotnet ef migrations add Inicial --output-dir Datos/Migraciones --namespace ServiTec.Servicios.Datos.Migraciones`; se marcó `internal` la clase de la migración. El archivo `ServiTecDbContextModelSnapshot.cs` se movió a `Datos/Migraciones` porque la herramienta lo dejó en una carpeta derivada del espacio de nombres.
- **Riesgos conocidos:** `ListarAsync` de órdenes no pagina (con decenas de miles de órdenes habría que paginar o limitar); el descuento de stock no usa control de concurrencia optimista (dos cierres simultáneos del mismo repuesto podrían competir; en esta aplicación de un solo centro de coordinación se acepta).
