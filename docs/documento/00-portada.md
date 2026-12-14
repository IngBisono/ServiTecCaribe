# ServiTec Caribe — Documento de diseño

**Asignatura:** INF033 — Programación Avanzada
**Práctica:** Final Integradora (enunciado del 7 de diciembre de 2026)
**Autor:** Javier (individual)
**Fecha:** 14/12/2026

---

## Qué es este documento

Justificación escrita de la solución de ServiTec Caribe: una aplicación de escritorio (C# / .NET 9, WPF, CommunityToolkit.Mvvm 8.4.2, EF Core con SQLite) que reemplaza las hojas de cálculo del centro de coordinación de Punta Cana. Cada afirmación apunta a clases reales del repositorio (`src/` y `tests/`) y a un cambio concreto del negocio. Las tres frases que la gerencia ya anunció (aplicación móvil para técnicos, posible migración de SQLite a SQL Server, nuevos tipos de equipo) pesan en cada decisión.

## Índice

| Sección | Contenido |
|---|---|
| 1. Arquitectura | Visión general, diagrama de capas, reglas de dependencia, por qué cinco proyectos |
| 2. Dominio (Bloque A) | Diagramas de clases y ubicación de cada comportamiento |
| 3. SOLID (Bloque B) | Un ejemplo aplicado por principio y el cambio de negocio que protege |
| 4. Patrones (Bloque C) | Tensiones del escenario, patrón, costo y patrones descartados |
| 5. Persistencia (Bloque D) | DbContext, TPH, migraciones, ciclo de vida y comparación EF Core frente a ADO.NET |
| 6. Reportes (Bloque E) | Qué corre en SQL y qué en memoria; comportamiento con 50 000 órdenes |
| 7. Presentación (Bloque F) | MVVM, asincronía, reutilización por la app móvil |
| 8. Refactoring (Bloque G) | `GestorOrdenes`: smells, principios violados y secuencia de refactorizaciones |
| 9. Eventos de cambio | Tabla de los seis eventos y estimación de un séptimo |
| 10. ADR | Tres registros de decisiones arquitectónicas |
| 11. Autoverificación | Respuestas a las siete preguntas, a modo de guion de defensa |

<div style="page-break-after: always"></div>
