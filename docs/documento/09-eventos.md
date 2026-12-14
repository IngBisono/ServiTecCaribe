# 9. Eventos de cambio

Un buen diseño se mide por cuántas clases hay que tocar cuando el negocio cambia. La tabla cuenta clases de código de la solución (los archivos generados, como migraciones, se indican aparte) y es honesta: donde un cambio obliga a modificar más de lo ideal, se dice.

## 9.1 Tabla de los seis eventos

| # | Evento de cambio | Clases que se modifican | Clases que se crean | Principio o patrón que absorbe el cambio |
|---|---|---|---|---|
| 1 | Nuevo tipo de equipo: dron de inspección, trasladable y sin certificación | `EquipoConfiguration` (una línea: `.HasValue<Dron>(nameof(Dron))` en el discriminador) | `Dron : Equipo, ITrasladable` (implementa `NombreTipo` y `CalcularSiguiente`); `DronConfiguration` si tiene columnas propias; una migración generada con `dotnet ef`. Opcional: filas en `DatosSemilla` | **OCP + LSP + ISP + Template Method.** `Equipo` ya admite subtipos: `CalcularSiguiente` es abstracto y el compilador exige implementarlo; el dron implementa solo `ITrasladable` (no `IRequiereCertificacion`), así que `OrdenTrabajo.Asignar` no le exige certificación. `EquiposCD`, `EquipoService` y los ViewModels trabajan con `Equipo` y con interfaces/DTOs (`EquipoDto.EsTrasladable`), y no cambian. La prioridad la dan las reglas por contrato; si el dron necesita una regla propia, es una clase `IReglaPrioridad` más |
| 2 | Nueva regla: hoteles Premium con calderas tienen prioridad crítica | `ReglasPrioridadIniciales` (una línea en `Crear()`) | `ReglaPremiumConCaldera : IReglaPrioridad` | **Strategy + OCP.** `CalculadoraPrioridad`, `ReglaPorTipoEquipo<TEquipo>`, `ReglaPorContrato`, `PoliticaSla` y `OrdenService` no cambian. La prueba `Evento_2_premium_con_caldera_es_critica_agregando_solo_una_regla` lo demuestra |
| 3 | Migración de SQLite a SQL Server | `ServiTecServiceCollectionExtensions` (`UseSqlite` → `UseSqlServer`); `DisenoDbContextFactory` (ídem); `ServiTec.Servicios.csproj` (paquete del proveedor); `ReportesAdoCD` (`SqliteConnection`/`SqliteCommand` y el `CAST AS REAL` están atados al proveedor); `App.ConstruirProveedor` (cadena de conexión). Opcional: `ReportesCD` (quitar los `(double)` y `Redondear`) | Migraciones nuevas para SQL Server (generadas); un script de traslado de los datos existentes | **DIP + Repository/Unit of Work + EF Core solo en Servicios.** Dominio, `OrdenService` y demás servicios, ViewModels y vistas no se enteran. TPH, las conversiones `HasConversion<string>()` y `HasPrecision(18, 2)` son portables. El costo real lo paga `ReportesAdoCD`, que por eso es la primera candidata a retirar |
| 4 | Aplicación móvil para los técnicos | Ninguna clase de Dominio ni de `ServiTec.Presentacion` para reutilizar lo existente. Si la pantalla móvil debe listar solo *mis* órdenes, `IOrdenService`/`OrdenService`/`IOrdenesCD`/`OrdenesCD` ganan un filtro por técnico (4 clases) | Proyecto `ServiTec.Movil` (vistas y raíz de composición); un ViewModel específico de técnico si el flujo difiere (por ejemplo `MisOrdenesViewModel`); y, si el móvil no accede a la base directamente, una API que expone los contratos y clientes HTTP que implementen `IOrdenService`, `IEquipoService`, `ICatalogoService` | **DIP + MVVM + proyecto `Presentacion` separado y sin `-windows`.** Los ViewModels solo conocen interfaces y DTOs (records); el móvil aporta otras implementaciones y otras vistas. Los contratos están en `Servicios/Contratos`; para consumirlos desde un cliente sin referenciar EF Core se movería a su propio ensamblado sin cambiar código |
| 5 | Al cerrar una orden también debe registrarse una auditoría | `ServiTecServiceCollectionExtensions` (una línea: `AddSingleton<IManejadorOrdenCerrada, …>`) | `AuditoriaOrdenCerrada : IManejadorOrdenCerrada`. Si la auditoría va a la base: una entidad `RegistroAuditoria`, su configuración y una migración | **Observer + OCP.** `OrdenService.PublicarAsync` recorre todos los `IManejadorOrdenCerrada` registrados. Dos matices: (a) si la auditoría debe saber *quién* cerró, `OrdenCerradaEvento` y `OrdenService.CerrarYGuardarAsync` ganan un campo; (b) un observador corre después del commit, por lo que **no garantiza** que la auditoría exista si la orden se cerró. Si la auditoría es obligatoria legalmente, hay que escribirla dentro de la misma unidad de trabajo, y entonces sí se modifica `OrdenService` |
| 6 | El volumen pasa de 500 a 50 000 órdenes por año | `OrdenesCD.ListarAsync`, `IOrdenesCD`, `OrdenService`, `IOrdenService` y `OrdenesViewModel` para paginar o limitar el listado (hoy `ListarAsync` no pagina). Para las vencidas: `OrdenTrabajoConfiguration` (índice parcial o filtro con `IN`) | Un DTO/parámetros de página y una migración para el índice | **Reportes resueltos en SQL + índices + `AsNoTracking`.** Los cuatro reportes ya agrupan en la base y los índices (`Estado, FechaLimite`; `FechaCierre`; `Tipo, FechaCreacion`) están definidos desde el modelo: no hay que reescribir ningún reporte. Lo pendiente es el listado de órdenes, que sin paginar traería todas las órdenes al `DataGrid` (ver 6.2) |

## 9.2 Qué dice esta tabla sobre el diseño

- Los eventos 1, 2 y 5 se resuelven **añadiendo** clases (más una línea de registro). Son los que más protege el diseño, y coinciden con los de mayor probabilidad según el relato.
- El evento 3 toca cuatro o cinco clases, todas dentro de `ServiTec.Servicios` salvo la cadena de conexión en `App`: el cambio queda en una sola capa.
- Los eventos 4 y 6 son de **extensión de la capa de servicios** (filtro por técnico, paginación): el diseño no los anticipó en los contratos actuales, y se declara.

## 9.3 Estimación de un evento no publicado

En la defensa se planteará un séptimo evento. Mi método para estimarlo en el momento, con un ejemplo: «**un hotel puede tener varios contratos**».

**Método (cuatro preguntas, en orden):**
1. **Aclarar el requisito**, porque cambia el alcance. Aquí: ¿varios contratos *sucesivos* (uno vigente a la vez, con historial) o *simultáneos* (por ejemplo, uno por tipo de equipo)? ¿Qué pasa con las órdenes ya creadas?
2. **Localizar el dato afectado** y seguir sus usos con búsqueda. `Hotel.TipoContrato` (enum) se usa en `Hotel`, `HotelConfiguration`, `HotelesCD`, `HotelDto`, `OrdenService.CrearAsync`, `DatosSemilla`, y en la firma de `IReglaPrioridad.Evaluar` y sus reglas.
3. **Clasificar cada clase afectada** como «se modifica», «se crea» o «ya está aislada».
4. **Decir qué no se toca y por qué**, apoyándome en el principio que lo protege.

**Estimación, contratos sucesivos (la lectura más probable):**

| Se modifica | Se crea | No se toca |
|---|---|---|
| `Hotel` (colección de contratos y `ContratoVigente(fecha)`), `HotelConfiguration`, `HotelesCD` (proyectar el contrato vigente), `EquiposCD.ObtenerConHotelAsync` (incluir contratos), `OrdenService.CrearAsync` (usar el contrato vigente en `Ahora`), `DatosSemilla` y sus pruebas | `Contrato` (tipo, vigente desde/hasta), `ContratoConfiguration`, una migración con traslado de datos (un contrato por hotel con el tipo actual) | `IReglaPrioridad`, `CalculadoraPrioridad`, `ReglaPorContrato`, `ReglaPorTipoEquipo<TEquipo>`, `PoliticaSla`, la jerarquía de `Equipo`, `OrdenTrabajo`, los reportes y los ViewModels |

Unas 6 clases modificadas, 2 creadas y una migración, todas en Dominio y Servicios. Las reglas de prioridad no cambian porque `OrdenService` sigue entregándoles un único `TipoContrato`: el que corresponde a la fecha.

**Si fueran simultáneos** y una regla debiera evaluar varios contratos a la vez, además cambiaría la firma de `IReglaPrioridad.Evaluar`, y con ella `CalculadoraPrioridad`, `ReglaPorContrato`, `ReglaPorTipoEquipo<TEquipo>` y las pruebas: unas 5 clases más. Es el costo de que la interfaz reciba `TipoContrato` como parámetro: era la suposición razonable del relato («cada hotel tiene un contrato»), y este evento la invalida. Otro ejemplo que estimaría con el mismo método: «los técnicos registran fotos desde el móvil» tocaría `OrdenTrabajo` (colección de adjuntos), una entidad nueva con su configuración y migración, y un servicio de almacenamiento de archivos tras una interfaz; no tocaría `Equipo` ni las reglas.

<div style="page-break-after: always"></div>
