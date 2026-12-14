# 6. Reportes con LINQ (Bloque E)

Los cuatro reportes de fin de mes están en `ReportesCD` (`IReportesCD`), atendidos por `ReporteService`, que convierte año y mes en un período `[desde, hasta)` con `Periodo.DeMes`. Cada llamada crea su propio contexto de solo lectura (`AsNoTracking`). El SQL de abajo es el generado por EF Core, obtenido con `ToQueryString()` sobre las mismas consultas que ejecuta el servicio (las comprueba `SqlReportesTests`).

## 6.1 Qué corre en la base y qué en memoria

| Reporte | En la base (SQL) | En memoria |
|---|---|---|
| Horas por técnico | Filtro por estado y período, `JOIN`, `GROUP BY`, `SUM`, `ORDER BY` | Conversión `double` → `decimal` y redondeo a 2 decimales (`ReportesCD.Redondear`) de las filas ya agregadas |
| Equipos con más fallas | Filtro, `GROUP BY`, `COUNT`, `ORDER BY`, `LIMIT 10` | Una segunda consulta acotada a los 10 equipos ya elegidos, para obtener hotel y `NombreTipo` (lógica de dominio no traducible a SQL), y armar el texto «Caldera CA-001» |
| Costo de repuestos por hotel | Filtro, 3 `JOIN`, `GROUP BY`, `SUM(Cantidad × CostoUnitario)`, `ORDER BY` (EF Core y ADO.NET) | Conversión y redondeo del total ya agregado |
| Órdenes vencidas | Filtro (`Estado <> 'Cerrada' AND FechaLimite < ahora`), `JOIN`, `ORDER BY` | Se materializa el equipo de cada orden vencida para nombrarlo y se calcula `HorasDeAtraso = ahora - FechaLimite` |

Regla aplicada: filtrar, agrupar y agregar siempre antes de `ToListAsync()`; en memoria solo se formatea lo ya reducido. Los listados (que no son reportes) siguen el mismo criterio: `OrdenesCD.ListarAsync` calcula `Vencida` y ordena en SQL, y solo materializa la fila del equipo para su nombre y capacidades; `EquiposCD.ListarPorHotelAsync` filtra por hotel en SQL y mapea en memoria porque `ProximoMantenimiento()` es lógica de dominio (acotado a los equipos de un hotel).

## 6.2 SQL generado y comportamiento con 50 000 órdenes

Índices definidos en `OrdenTrabajoConfiguration` (y creados por la migración `Inicial`): `IX_Ordenes_Estado_FechaLimite`, `IX_Ordenes_FechaCierre`, `IX_Ordenes_Tipo_FechaCreacion`, más los de clave foránea `IX_Ordenes_EquipoId`, `IX_Ordenes_TecnicoId` y `IX_RepuestosUsados_OrdenTrabajoId`. Las estimaciones de abajo son razonamiento sobre el plan de ejecución, **no mediciones**: el ejemplo de 50 000 órdenes no se ha cargado en la base.

### Horas por técnico

```sql
SELECT "o"."TecnicoId", "t"."Nombre" AS "Tecnico",
       COALESCE(SUM(CAST(COALESCE("o"."HorasTrabajadas", '0.0') AS REAL)), 0.0) AS "Horas"
FROM "Ordenes" AS "o"
LEFT JOIN "Tecnicos" AS "t" ON "o"."TecnicoId" = "t"."Id"
WHERE "o"."Estado" = 'Cerrada' AND "o"."TecnicoId" IS NOT NULL
  AND "o"."FechaCierre" >= @__desde_0 AND "o"."FechaCierre" < @__hasta_1
GROUP BY "o"."TecnicoId", "t"."Nombre"
ORDER BY COALESCE(SUM(CAST(COALESCE("o"."HorasTrabajadas", '0.0') AS REAL)), 0.0) DESC, "t"."Nombre"
```

Con 50 000 órdenes al año, el mes tiene del orden de 4 000 órdenes. `IX_Ordenes_FechaCierre` permite un rango acotado al mes; el resto del trabajo es agrupar esas filas por técnico (pocas decenas de grupos). El resultado que llega a memoria son tantas filas como técnicos, no como órdenes. Escala bien: el costo depende del tamaño del mes, no del histórico.

### Equipos con más fallas

```sql
SELECT "o"."EquipoId", COUNT(*) AS "Fallas"
FROM "Ordenes" AS "o"
WHERE "o"."Tipo" = 'Correctiva' AND "o"."FechaCreacion" >= @__desde_0 AND "o"."FechaCreacion" < @__hasta_1
GROUP BY "o"."EquipoId"
ORDER BY COUNT(*) DESC, "o"."EquipoId"
LIMIT @__p_2
```

`IX_Ordenes_Tipo_FechaCreacion` sirve exactamente a este filtro (igualdad por `Tipo` y rango por `FechaCreacion`). La base agrupa y ordena el mes entero, pero solo viaja el top 10; la consulta de nombres posterior es de 10 filas por clave primaria. Escala bien.

### Costo de repuestos por hotel

```sql
SELECT "e"."HotelId", "h"."Nombre" AS "Hotel",
       COALESCE(SUM(CAST("r"."Cantidad" AS REAL) * CAST("r"."CostoUnitario" AS REAL)), 0.0) AS "Costo"
FROM "Ordenes" AS "o"
INNER JOIN "RepuestosUsados" AS "r" ON "o"."Id" = "r"."OrdenTrabajoId"
INNER JOIN "Equipos" AS "e" ON "o"."EquipoId" = "e"."Id"
INNER JOIN "Hoteles" AS "h" ON "e"."HotelId" = "h"."Id"
WHERE "o"."Estado" = 'Cerrada' AND "o"."FechaCierre" >= @__desde_0 AND "o"."FechaCierre" < @__hasta_1
GROUP BY "e"."HotelId", "h"."Nombre"
ORDER BY COALESCE(SUM(CAST("r"."Cantidad" AS REAL) * CAST("r"."CostoUnitario" AS REAL)), 0.0) DESC, "h"."Nombre"
```

Es el reporte más caro porque cruza tres tablas, pero igual parte del rango `FechaCierre` (≈ 4 000 órdenes del mes), y desde ahí navega por las claves foráneas indexadas (`IX_RepuestosUsados_OrdenTrabajoId`, clave primaria de `Equipos` y `Hoteles`). El resultado son tantas filas como hoteles. La versión ADO.NET ejecuta el mismo SQL.

### Órdenes vencidas

```sql
SELECT "o"."Id", "h"."Nombre", "e"."Id", "e"."FechaInstalacion", "e"."HotelId", "e"."Marca", "e"."NumeroSerie",
       "e"."TipoEquipo", "e"."Ubicacion", "e"."UltimoMantenimiento", "e"."EnTaller", "e"."TemperaturaMaxima",
       "e"."TemperaturaMinima", "e"."HorasUsoDiario", "o"."Prioridad", "o"."FechaLimite"
FROM "Ordenes" AS "o"
INNER JOIN "Equipos" AS "e" ON "o"."EquipoId" = "e"."Id"
INNER JOIN "Hoteles" AS "h" ON "e"."HotelId" = "h"."Id"
WHERE "o"."Estado" <> 'Cerrada' AND "o"."FechaLimite" < @__ahora_0
ORDER BY "o"."FechaLimite", "o"."Id"
```

Aquí está el punto débil. No es acumulativo por mes sino por estado: casi todas las 50 000 órdenes están cerradas y solo unas pocas son candidatas a vencidas, de modo que el resultado es pequeño. Pero el predicado `Estado <> 'Cerrada'` es una desigualdad, y un índice compuesto `(Estado, FechaLimite)` se aprovecha plenamente con igualdad en la primera columna; con `<>` SQLite probablemente recorre el índice o la tabla completos. Con un histórico creciente, el reporte se degradaría de forma lineal aunque devuelva pocas filas. Dos arreglos baratos, ninguno aplicado todavía: reescribir el filtro como `Estado IN ('Abierta','Asignada','EnProceso')` (igualdades que el índice sí usa) o un índice parcial con `HasFilter("Estado <> 'Cerrada'")`, que solo contiene las órdenes abiertas y se mantiene pequeño. Además el reporte trae todas las columnas del equipo (hace falta para `NombreTipo`); si hubiera cientos de vencidas convendría paginar o limitar.

## 6.3 Comparación con la alternativa que descarté

Evaluar en memoria (`ToListAsync()` de todas las órdenes y luego `GroupBy`) haría que el costo creciera con el histórico entero en cada reporte: 50 000 órdenes materializadas con sus seguimientos, más sus equipos y repuestos, para devolver una tabla de diez filas. La diferencia entre filtrar antes o después de `ToListAsync()` es la que pregunta la autoverificación 5 (ver sección 11).

<div style="page-break-after: always"></div>
