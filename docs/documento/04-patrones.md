# 4. Patrones de diseño (Bloque C)

Cada patrón responde a una frase concreta del relato y declara el costo que introduce. Un patrón sin tensión que lo justifique sería sobreingeniería; al final de la sección están los que descarté.

## 4.1 Resumen

| # | Tensión del escenario (cita del relato) | Patrón | Clases reales |
|---|---|---|---|
| 1 | Acceso a datos: «posible migración de SQLite a SQL Server», y el cierre debe guardar orden, inventario y repuestos usados juntos | Repository + Unit of Work (con Factory para el ciclo de vida) | `IUnidadTrabajo`, `UnidadTrabajo`, `IUnidadTrabajoFactory`, `UnidadTrabajoFactory`, `OrdenesCD`, `EquiposCD`, `HotelesCD`, `TecnicosCD`, `RepuestosCD` |
| 2 | «Todos los equipos reciben mantenimiento preventivo, pero cada tipo calcula su próxima fecha de forma distinta» | Template Method | `Equipo.ProximoMantenimiento()` y `CalcularSiguiente` en los cinco subtipos |
| 3 | «La prioridad depende del tipo de equipo y del contrato. Las reglas cambian a menudo y la gerencia quiere añadir nuevas sin “tocar todo”» | Strategy (reglas enchufables) | `IReglaPrioridad`, `ReglaPorTipoEquipo<TEquipo>`, `ReglaPorContrato`, `CalculadoraPrioridad`, `ReglasPrioridadIniciales` |
| 4 | «Cuando una orden se cierra, hay que avisar al hotel…» y, luego, la auditoría del evento 5 | Observer | `IManejadorOrdenCerrada`, `OrdenCerradaEvento`, `NotificadorHotelSimulado`, `OrdenService.PublicarAsync` |

## 4.2 Repository + Unit of Work (acceso a datos)

**Problema que resuelve.** El servicio necesita datos y transacciones sin conocer EF Core. `IOrdenesCD`, `IEquiposCD`, etc. (Repository) ocultan las consultas; `IUnidadTrabajo` agrupa los repositorios que comparten **un mismo `DbContext`** y expone `GuardarAsync` (Unit of Work), de modo que `CerrarAsync` carga la orden, descuenta el inventario y guarda todo en una sola transacción. `UnidadTrabajoFactory` crea una unidad por operación a partir de `IDbContextFactory<ServiTecDbContext>`. Los repositorios devuelven entidades con seguimiento cuando el dominio debe modificarlas (`ObtenerParaCerrarAsync`) y DTOs de solo lectura cuando solo se muestran (`ListarAsync`).

**Complejidad que introduce.** Una capa más: interfaces `I…CD`, implementaciones, la unidad y su fábrica (unas 10 clases para algo que EF ya hace con `DbSet`). EF Core ya implementa Repository y Unit of Work en `DbSet`/`DbContext`, así que mi capa se justifica por el aislamiento (cambiar de proveedor y que el servicio no vea `IQueryable`), no por el patrón en sí. Además, quien añada una consulta nueva debe decidir en qué `*CD` va.

## 4.3 Template Method (mantenimiento preventivo)

**Problema que resuelve.** El algoritmo es único (tomar `UltimoMantenimiento ?? FechaInstalacion` y proyectar) y el intervalo es distinto por tipo. `Equipo.ProximoMantenimiento()` fija el esqueleto y cada subtipo implementa solo `CalcularSiguiente`: `AireAcondicionado` suma 90 días, `Caldera` 180, `CamaraFrigorifica` 30, `Ascensor` salta al día 1 del mes siguiente y `PlantaElectrica` usa 250 horas según `HorasUsoDiario` con tope de 180 días. Un tipo nuevo no puede olvidar el cálculo: es abstracto.

**Complejidad que introduce.** Herencia: el algoritmo queda repartido entre la base y los subtipos, y para entender el cálculo de una caldera hay que leer dos clases. Se acepta porque la variación es de un solo paso. Si los intervalos pasaran a ser datos configurables por contrato, el patrón correcto sería Strategy y no Template Method; hoy no hay esa tensión.

## 4.4 Strategy (prioridad de las órdenes)

**Problema que resuelve.** La prioridad depende de combinaciones que cambian a menudo. Cada regla es una clase que implementa `IReglaPrioridad` y devuelve una prioridad o `null` si no aplica; `CalculadoraPrioridad` toma el máximo de las que aplican y `Media` si ninguna lo hace. Añadir o quitar una regla es crear o borrar una clase y una línea en `ReglasPrioridadIniciales.Crear()`. Justificación ampliada en ADR-3.

**Complejidad que introduce.** Las reglas están desperdigadas en varias clases y la regla efectiva de un caso (por qué esta orden salió `Alta`) hay que reconstruirla evaluando todas. Además la semántica «gana la máxima» es una decisión de negocio fija en `CalculadoraPrioridad`: una regla que quiera *bajar* una prioridad (por ejemplo, «garantía de fábrica baja a Media aunque sea ascensor») no cabe sin cambiar la calculadora.

## 4.5 Observer (cierre de orden)

**Problema que resuelve.** Al cerrar una orden hay que avisar al hotel y, según el evento 5, auditar. `OrdenService` publica un `OrdenCerradaEvento` a todos los `IManejadorOrdenCerrada` registrados, **después** de confirmar la transacción (`PublicarAsync`). El primer observador es `NotificadorHotelSimulado`, que escribe en `notificaciones.log`. Añadir una reacción es registrar otro manejador.

Nota sobre el inventario: el relato menciona «actualizar el inventario de repuestos» junto al aviso, pero **no** lo trato como observador. El descuento (`Repuesto.Descontar`, invocado desde `OrdenTrabajo.Cerrar`) debe ser atómico con el cierre: si falla, la orden no puede quedar cerrada. Un observador posterior al commit no ofrece esa garantía.

**Complejidad que introduce.** Un observador roto no puede deshacer el cierre: `PublicarAsync` captura la excepción, la registra con `ILogger` y sigue con los demás, de modo que **si el aviso al hotel falla, la orden queda cerrada y el hotel no se entera** (declarado en ADR-2). Además, el orden de ejecución de los manejadores no está garantizado y el flujo del cierre ya no se lee de arriba abajo en un solo método.

## 4.6 Patrones considerados y descartados

| Patrón | Por qué no |
|---|---|
| **State** para `EstadoOrden` | Son cuatro estados lineales (`Abierta → Asignada → EnProceso → Cerrada`) sin ramas ni comportamiento propio por estado. Los métodos guardianes `Asignar`, `Iniciar` y `Cerrar` con `ExigirEstado` caben en pocas líneas; cuatro clases de estado más un contexto serían más código que el problema. Reconsideraría State si aparecieran estados con comportamiento distinto (por ejemplo «En espera de repuesto» o «Reabierta») |
| **Jerarquía de contrato** (`ContratoBasico`, `ContratoPremium`, …) | El contrato no tiene comportamiento propio; sus efectos viven en las reglas de prioridad. Por eso es un enum (`TipoContrato`) |
| **Factory / Abstract Factory** para crear equipos | Los constructores públicos de cada subtipo ya validan; no hay una decisión de creación compleja. La única fábrica que uso (`IUnidadTrabajoFactory`) responde a la necesidad de un `DbContext` por operación |
| **Singleton** explícito | El contenedor de DI ya registra como único lo que debe serlo (`CalculadoraPrioridad`, `NotificadorHotelSimulado`, la fábrica de contextos) |
| **Decorator / Specification** para las reglas de prioridad | Las reglas actuales no se combinan entre sí; basta el máximo |

<div style="page-break-after: always"></div>
