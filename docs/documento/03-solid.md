# 3. Principios SOLID (Bloque B)

Un ejemplo real de mi solución por principio, con el cambio futuro del negocio que protege.

| Principio | Ejemplo en la solución | Cambio del negocio que protege (una línea) |
|---|---|---|
| **S** — Responsabilidad única | Cada clase del cierre tiene un solo motivo para cambiar: `OrdenTrabajo.Cerrar` (reglas), `OrdenService.CerrarAsync` (orquestación y transacción), `OrdenesCD` (consultas), `NotificadorHotelSimulado` (el aviso al hotel) | Pasar del aviso simulado a un correo real solo toca `NotificadorHotelSimulado` (o su reemplazo), no la lógica del cierre |
| **O** — Abierto/cerrado | `IReglaPrioridad` + `CalculadoraPrioridad`: una regla nueva es una clase nueva; la calculadora y las reglas existentes no se modifican | Gerencia añade reglas «sin tocar todo», como Premium con calderas en prioridad crítica |
| **L** — Sustitución de Liskov | Los cinco subtipos de `Equipo` cumplen `ProximoMantenimiento()` y `RegistrarMantenimiento()` sin lanzar `NotSupportedException`; lo que no todos pueden hacer está en interfaces. `EquipoTests` y `EquiposCD.ListarPorHotelAsync` tratan a todos por igual | Añadir un tipo de equipo (el dron) no obliga a revisar el código que recorre `IEnumerable<Equipo>` |
| **I** — Segregación de interfaces | `ITrasladable`, `IRegistraTemperatura` e `IRequiereCertificacion` son tres interfaces pequeñas, no una `IEquipoCompleto`. En datos, `IOrdenesCD`, `IEquiposCD`, `IHotelesCD`, `ITecnicosCD`, `IRepuestosCD` exponen solo lo que usan los servicios, y los reportes tienen su propia interfaz (`IReportesCD`) | Un equipo que solo es trasladable (dron) implementa una interfaz y nada más; un cambio en los reportes no recompila a quien solo crea órdenes |
| **D** — Inversión de dependencias | `OrdenService` depende de `IUnidadTrabajoFactory`, `IManejadorOrdenCerrada`, `CalculadoraPrioridad` y `TimeProvider`, no de EF Core ni de un notificador concreto; los ViewModels dependen de `IOrdenService`, `IEquipoService`, `ICatalogoService`, `IReporteService` | Migrar a SQL Server y reutilizar los ViewModels en la app móvil sin reescribirlos |

## 3.1 Preguntas del bloque

**¿Qué clase modificaría para añadir la regla «hoteles Premium con calderas tienen prioridad crítica»?**

Ninguna clase existente cambia de lógica. Creo una clase nueva (por ejemplo `ReglaPremiumConCaldera : IReglaPrioridad`, que devuelve `Prioridad.Critica` cuando `equipo is Caldera` y el contrato es `TipoContrato.Premium`, y `null` en otro caso) y agrego **una línea** a `ReglasPrioridadIniciales.Crear()`, el catálogo de reglas vigentes que `AddServiTec` entrega a `CalculadoraPrioridad`. La calculadora toma el máximo de las reglas aplicables, así que una caldera de un hotel Premium pasa de `Alta` (por contrato) a `Critica`; el plazo de 4 horas ya existe en `PoliticaSla`. La prueba `Evento_2_premium_con_caldera_es_critica_agregando_solo_una_regla` (`CalculadoraPrioridadTests`) demuestra el cambio con una regla añadida a la lista y comprueba que un aire acondicionado Premium sigue en `Alta`.

Costo: el catálogo `ReglasPrioridadIniciales` se edita (una línea) y las órdenes ya creadas conservan la prioridad con que nacieron; la regla nueva solo afecta a órdenes nuevas.

**¿Quién crea las dependencias de sus ViewModels?**

Las recibe cada ViewModel por constructor y las crea el contenedor de inyección de dependencias, no el ViewModel. En `App.ConstruirProveedor()` (`ServiTec.Wpf/App.xaml.cs`) se llama a `AddServiTec(...)` para los servicios y se registran `OrdenesViewModel`, `EquiposPorHotelViewModel`, `ReportesViewModel`, `MainViewModel` y `MainWindow`; `App.OnStartup` pide `MainWindow` al contenedor y este construye todo el grafo. `OrdenesViewModel` recibe `IOrdenService`, `IEquipoService` e `ICatalogoService`; `ReportesViewModel` recibe `IReporteService`.

Consecuencias de que las reciba: en las pruebas se sustituyen por los falsos de `ServiciosFalsos.cs` y un `FakeTimeProvider`, así `OrdenesViewModelTests` corre sin base de datos y sin WPF; la app móvil pasa otras implementaciones sin tocar el ViewModel. Si las creara con `new`, quedaría acoplado a las clases concretas y a SQLite, y no se podría probar ni reutilizar en el móvil.

<div style="page-break-after: always"></div>
