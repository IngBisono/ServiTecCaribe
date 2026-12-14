# 8. Refactoring (Bloque G)

El sistema anterior tenía una clase `GestorOrdenes` que abría la conexión, leía y guardaba órdenes con SQL a mano, calculaba la prioridad con un `switch` de unas 200 líneas por tipo de equipo y contrato, enviaba el correo al hotel, descontaba repuestos y mostraba un `MessageBox`. No existe en mi solución; este bloque describe cómo llegaría de esa clase a la arquitectura que entrego, y cada paso apunta a la clase real donde termina cada responsabilidad.

## 8.1 Smells y principio que viola cada uno

| # | Smell | Evidencia en `GestorOrdenes` | Principio violado | Dónde vive hoy en mi solución |
|---|---|---|---|---|
| 1 | Clase Dios (*God Class* / *Large Class*) | Hace seis cosas: conexión, SQL, prioridad, correo, inventario, interfaz | **SRP**: seis motivos de cambio en una clase | Repartidas en `OrdenService`, `OrdenesCD`, `CalculadoraPrioridad`, `NotificadorHotelSimulado`, `OrdenTrabajo`/`Repuesto`, `OrdenesViewModel` |
| 2 | *Switch Statements* / método largo (≈200 líneas) | `switch` por tipo de equipo × contrato | **OCP**: cada regla nueva exige editar el `switch` y arriesga las demás | `IReglaPrioridad` + `ReglaPorTipoEquipo<TEquipo>`, `ReglaPorContrato` |
| 3 | Dependencia concreta de infraestructura | Abre la conexión y escribe SQL a mano dentro de la lógica | **DIP**: la regla de negocio depende del proveedor de base de datos | `IUnidadTrabajo`, `IOrdenesCD`; EF Core solo en Servicios |
| 4 | Interfaz de usuario dentro de la lógica | `MessageBox` desde la clase de negocio | **SRP** y **DIP**: la lógica no se puede probar ni reutilizar sin ventana | `ReglaNegocioException` → `ViewModelBase.MensajeError` |
| 5 | Efectos colaterales acoplados (*Divergent Change*) | El correo al hotel está cableado dentro del cierre | **OCP** y **SRP**: añadir una auditoría obliga a modificar el cierre | `IManejadorOrdenCerrada` (Observer) |
| 6 | Reglas de dominio en un gestor (*Anemic Domain* / *Feature Envy*) | El inventario se descuenta desde fuera de las entidades, sin validar | **SRP**/encapsulación: cualquiera puede dejar stock negativo | `Repuesto.Descontar`, `OrdenTrabajo.Cerrar` |
| 7 | Imposible de probar (consecuencia) | Sin interfaces; toca base, correo y pantalla a la vez | **DIP** | `ServiciosFalsos`, `FakeTimeProvider`, SQLite en memoria |

## 8.2 Secuencia ordenada de refactorizaciones

No es una reescritura: `GestorOrdenes` sigue funcionando en cada paso, y cada paso termina con las pruebas en verde y con un *commit* propio. Cada extracción deja en `GestorOrdenes` una delegación a la clase nueva, de modo que quien lo llama no cambia hasta el último paso.

| Paso | Refactorización | Resultado | Verificación |
|---|---|---|---|
| 0 | **Pruebas de caracterización** sobre la clase tal como está | Red de seguridad antes de tocar nada | Ellas mismas: se ejecutan contra el código original y deben pasar |
| 1 | *Extract Method* + *Extract Class* del `switch`: mover el cálculo, sin cambiar una línea de su lógica, a una clase `CalculadoraPrioridad` pura (equipo y contrato entran, prioridad sale) | La prioridad deja de depender de la base y del correo | Las pruebas de caracterización de prioridad (las 15 combinaciones) comparan salida vieja y nueva |
| 2 | *Replace Conditional with Polymorphism*: el `switch` pasa a clases `IReglaPrioridad` y la calculadora toma el máximo | Cambia la forma, no el comportamiento; se cierra a modificación | La misma tabla de combinaciones; cualquier diferencia revela una regla mal traducida (por ejemplo, un `switch` que *devolvía* un valor frente a un máximo de reglas) |
| 3 | Extraer el `MessageBox`: la lógica devuelve resultado o lanza `ReglaNegocioException`; la pantalla decide cómo mostrarlo | La lógica ya no conoce la interfaz | Prueba que verifica el mensaje de la excepción en lugar de la ventana |
| 4 | Extraer el correo: interfaz de notificación y manejador `IManejadorOrdenCerrada` invocado después de guardar | El cierre no sabe cómo se avisa | Prueba con un manejador falso que registra el evento (modelo: `CierreObserverTests`) |
| 5 | Mover el descuento de inventario al dominio (`Repuesto.Descontar`, `OrdenTrabajo.Cerrar`), validando antes de modificar | Stock negativo imposible | Pruebas de stock insuficiente y de cierre que no deja el inventario a medias (modelo: `OrdenTrabajoTests`) |
| 6 | Extraer el SQL a un repositorio detrás de una interfaz (`IOrdenesCD`) y envolverlo en una unidad de trabajo; después reemplazar el SQL manual por EF Core | `GestorOrdenes` ya no abre conexiones | Prueba de integración sobre una base real con los mismos datos antes y después, comparando filas (modelo: `OrdenServiceTests` sobre SQLite en memoria) |
| 7 | Lo que queda de `GestorOrdenes` es orquestación: se renombra `OrdenService` y se expone por `IOrdenService` | La clase original desaparece | Todas las pruebas anteriores siguen verdes |

## 8.3 Preguntas del bloque

**¿Por qué empezaría por el paso que elegí?**

Empiezo por el paso 0 (pruebas de caracterización) y, dentro de lo que se extrae, por la prioridad (pasos 1 y 2). Las pruebas van primero porque no puedo afirmar que un cambio conserva el comportamiento sin haber fijado antes lo que hace hoy. La prioridad va primera entre las extracciones por tres razones: (a) el relato dice que sus reglas «cambian a menudo», así que es donde el `switch` de 200 líneas causa más daño y donde el retorno de la inversión es mayor; (b) es una función pura (equipo y contrato entran, prioridad sale), sin base de datos, correo ni pantalla, por lo que es la parte más fácil de caracterizar de forma exhaustiva: son 15 combinaciones, una tabla completa; (c) no cambia ningún dato persistido, así que si algo sale mal no hay que reparar registros. Dejaría el SQL (paso 6) para el final porque es el cambio de mayor riesgo y el que necesita la red de seguridad más completa.

**¿Cómo comprobaría que cada paso conserva el comportamiento original?**

- **Pruebas de caracterización** (paso 0): se escriben contra el código existente, capturando su salida actual aunque no sea la deseable, y deben pasar sin modificarse después de cada paso. Para la prioridad, una tabla completa de las combinaciones tipo × contrato; para el cierre, una base de ejemplo y la comprobación del estado final (inventario, orden y registro del correo).
- **Compilar y ejecutar el conjunto completo** después de cada paso, antes de continuar. Un paso que no deja el conjunto en verde se revierte, no se arregla encima.
- **Pasos pequeños, un *commit* por paso**, con delegación desde `GestorOrdenes` para no tocar a los llamadores hasta el final.
- **Comparación antes/después** donde hay datos (paso 6): se ejecuta la misma operación sobre dos copias de la misma base, una con el código viejo y otra con el nuevo, y se comparan las tablas.
- **Un cambio de comportamiento deseado se separa de la refactorización**: si al traducir el `switch` descubro un error del original, lo dejo documentado y lo corrijo en un *commit* aparte, no dentro de la extracción.

<div style="page-break-after: always"></div>
