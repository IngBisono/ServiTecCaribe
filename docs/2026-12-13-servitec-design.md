# ServiTec Caribe — Diseño (Práctica Final INF033)

Fecha: 2026-12-13 · Autor: Javier (individual) · Entrega: 2026-12-14 18:00 · Presupuesto: ~6 h

## 1. Intención

Aplicación de escritorio para el centro de coordinación de ServiTec Caribe (mantenimiento técnico de equipos en hoteles de Punta Cana), que reemplaza las hojas de cálculo con órdenes de trabajo. El objetivo real es **aprobar con la calificación máxima**: la rúbrica premia tanto el código como la justificación, y sobre todo que el diseño absorba los tres cambios anunciados (app móvil, migración a SQL Server, nuevos tipos de equipo) tocando el menor número de clases posible.

## 2. Objetivos, no-objetivos, anti-objetivos

**Objetivos**
- Solución VS por capas que compila y ejecuta, con la base SQLite creada por migraciones y datos de ejemplo.
- Los 7 bloques (A–G) resueltos en código y por escrito; tabla de 6 eventos; 3 ADR; comparación EF Core vs ADO.NET.
- Documento de diseño en **PDF** con diagrama de clases y diagrama de capas.
- Preparar la defensa oral: cada decisión debe poder defenderse con «qué cambio protege» y «qué cuesta».

**No-objetivos**
- Correo real al hotel (se simula con una implementación que escribe en un registro).
- Autenticación, usuarios, roles, impresión, exportación.
- Interfaz pulida: funcional y limpia, no diseñada.
- Edición completa de catálogos (hoteles, técnicos, repuestos): se cargan con datos semilla.

**Anti-objetivos (fallaría aunque funcione)**
- Lógica de negocio en code-behind, WinForms, o EF Core referenciado fuera de la capa de servicio (anula criterios).
- Un tipo de equipo que herede una operación que no puede cumplir.
- Patrones sin tensión del escenario que los justifique (se penaliza como sobreingeniería).
- Reportes evaluados en memoria cuando pueden resolverse en la base.
- ADR sin consecuencias negativas.

## 3. Restricciones

- Stack obligatorio: C# / .NET 9, WPF, CommunityToolkit.Mvvm 8.4.2, EF Core + SQLite, LINQ.
- Convención del autor: clases de acceso a datos con sufijo **`CD`** (`OrdenesCD`, `ReportesAdoCD`…).
- Equipo de trabajo: laptop Windows del autor. El shell remoto de Claude en esa máquina es una VM Linux: ahí se compilan y prueban Dominio, Servicios y Pruebas (y WPF compila con `EnableWindowsTargeting`), pero **la app WPF solo se ejecuta en Windows** (Visual Studio o `dotnet run`). La verificación visual final la hace el autor.
- Git dentro de la carpeta conectada requiere permiso de borrado (git borra sus archivos `.lock`).

## 4. Enfoques considerados

| Enfoque | Qué es | Ventaja | Costo |
|---|---|---|---|
| A. Servicios con DbContext directo | Los servicios consultan EF sin repositorios | Menos clases; calca «EF solo en servicio» | Mezcla reglas y consultas; patrón de acceso a datos débil; sin lugar para `*CD` |
| **B. Capa de servicio con `*CD` internas (elegido)** | Un proyecto Servicios: servicios orquestan, clases `*CD` (Repository + Unit of Work) acceden a datos; EF solo aquí | Cumple la regla literal; Repository real para el bloque C; migración a SQL Server en un punto | Más clases y una indirección a justificar |
| C. Proyecto Datos separado | 4 capas clásicas | Separación «de libro» | EF fuera de la capa de servicio: riesgo de penalización literal; más proyectos |

Elegido **B** por el autor: es el único que cumple la regla literal del curso y da a cada patrón una tensión real.

## 5. Arquitectura

```
ServiTec.sln
├─ ServiTec.Dominio       (net9.0, sin dependencias)         entidades, reglas, interfaces de capacidad
├─ ServiTec.Servicios     (net9.0 → Dominio, EF Core)         contratos, DTOs, servicios, Datos/*CD, DbContext, migraciones
├─ ServiTec.Presentacion  (net9.0 → Servicios, CommunityToolkit.Mvvm)   todos los ViewModels
├─ ServiTec.Wpf           (net9.0-windows → Presentacion, Servicios)    App (raíz de composición), MainWindow, Views, convertidores, estilos
└─ ServiTec.Pruebas       (xUnit → Dominio, Servicios)         dominio, reglas, reportes sobre SQLite en memoria
```

- Dependencias en una sola dirección: Wpf → Presentacion → Servicios → Dominio (Wpf también referencia Servicios para componer el contenedor).
- **ServiTec.Presentacion existe aparte y es net9.0 (sin `-windows`)** para que el compilador impida que un ViewModel use WPF, y para que una futura app móvil (MAUI) reutilice los ViewModels sin cambios.
- **Solo ServiTec.Servicios referencia EF Core / Microsoft.Data.Sqlite.** Wpf solo invoca `services.AddServiTec(opciones)` en `App.xaml.cs`; no usa tipos de EF.
- ViewModels dependen solo de interfaces (`IOrdenService`, `IEquipoService`, `ICatalogoService`, `IReporteService`), `TimeProvider` y DTOs (records). Los reciben por constructor; los crea el contenedor `Microsoft.Extensions.DependencyInjection` en `App`.
- Contratos y DTOs viven en `Servicios/Contratos`; si la app móvil lo requiere, se mueven a su propio ensamblado sin cambiar código (anotado en el evento 4).

## 6. Modelo de dominio

**Hotel**: `Nombre`, `Email`, `TipoContrato` (enum `Basico | Premium | GarantiaFabrica`). Enum y no jerarquía: el contrato no tiene comportamiento propio; las diferencias viven en reglas de prioridad. Si se elimina Garantía de fábrica, desaparece el valor del enum y las reglas que lo mencionan; nada más se toca.

**Equipo (abstracta)**: `NumeroSerie`, `Marca`, `Ubicacion`, `FechaInstalacion`, `UltimoMantenimiento?`, `HotelId`. Validaciones en el constructor/métodos (serie y marca obligatorias, instalación no futura). Comportamiento común: mantenimiento preventivo vía **Template Method**:
- `public DateOnly ProximoMantenimiento()` = fecha base (`UltimoMantenimiento ?? FechaInstalacion`) + `protected abstract CalcularSiguiente(fechaBase)`.
- `RegistrarMantenimiento(fecha)` (al cerrar una preventiva).

| Subtipo | Próxima fecha | Capacidades |
|---|---|---|
| AireAcondicionado | +90 días | `ITrasladable` |
| Caldera | +180 días | `IRequiereCertificacion` |
| Ascensor | día 1 del mes siguiente (inspección mensual calendario) | `IRequiereCertificacion` |
| CamaraFrigorifica | +30 días | `IRegistraTemperatura` (rango mín/máx) |
| PlantaElectrica | +250 horas de operación según `HorasUsoDiario` (tope 180 días) | — |

**Capacidades como interfaces** (no métodos de la base): `ITrasladable` (`EnTaller`, `EnviarAlTaller()`, `RetornarDelTaller()`), `IRegistraTemperatura` (`TemperaturaMinima/Maxima`, `EsTemperaturaAceptable(t)`), `IRequiereCertificacion` (marcador). Así ningún tipo hereda lo que no puede hacer; el dron futuro implementa `ITrasladable` y nada más.

**Tecnico**: `Nombre`, `CertificacionVenceEl?`, `TieneCertificacionVigente(hoy)`. El relato habla de «certificación vigente» en singular: una sola fecha de vencimiento por técnico.

**Repuesto**: `Codigo`, `Nombre`, `CostoUnitario`, `Stock`; `Descontar(cantidad)` valida stock suficiente.

**OrdenTrabajo**: `EquipoId`, `TecnicoId?`, `Tipo` (`Preventiva | Correctiva`), `Descripcion`, `Estado` (`Abierta → Asignada → EnProceso → Cerrada`), `Prioridad`, `FechaCreacion`, `FechaLimite`, `FechaCierre?`, `HorasTrabajadas?`, `TemperaturaRegistrada?`, `RepuestosUsados`.
- `Asignar(tecnico, hoy)`: solo desde Abierta; si el equipo es `IRequiereCertificacion` exige certificación vigente.
- `Iniciar()`: solo desde Asignada.
- `Cerrar(horas, repuestos, temperatura?, ahora)`: solo desde EnProceso; horas > 0; si el equipo es `IRegistraTemperatura` la temperatura es obligatoria; descuenta cada repuesto (`Repuesto.Descontar`) y guarda el **costo unitario de ese momento** en `RepuestoUsado`; si es preventiva, `equipo.RegistrarMantenimiento`.
- Estados con enum + métodos guardianes; **no** se usa el patrón State (4 estados lineales: sería sobreingeniería; se dice en el bloque C).
- `FechaLimite` = creación + SLA por prioridad: Crítica 4 h · Alta 24 h · Media 72 h · Baja 7 días. **Vencida** = no cerrada y `FechaLimite < ahora`.
- **Falla** = orden `Correctiva`.

**Prioridad** (`Baja | Media | Alta | Critica`) — **Strategy / conjunto de reglas enchufables** en Dominio:
- `IReglaPrioridad { Prioridad? Evaluar(Equipo, TipoContrato) }`; `CalculadoraPrioridad(IEnumerable<IReglaPrioridad>)` devuelve la mayor de las reglas aplicables, o `Media` si ninguna aplica.
- Reglas iniciales: Ascensor → Alta · CámaraFrigorífica → Alta · Contrato Premium → Alta · Contrato Básico → Baja · Garantía de fábrica → Media.
- Evento 2 (Premium + Caldera → Crítica) = **una clase nueva** + una línea de registro en DI; ninguna clase existente cambia.

El tiempo se inyecta con `TimeProvider` (.NET 8+) para que vencidas y SLA sean comprobables en pruebas.

## 7. Servicios y persistencia

- `ServiTecDbContext` en `Servicios/Datos`. Jerarquía de equipos con **TPH** (una tabla `Equipos`, discriminador `TipoEquipo`): los reportes recorren todos los equipos sin joins; costo: columnas de subtipo nulas (justificado en ADR de persistencia).
- Relaciones: Hotel 1–N Equipo; Equipo 1–N Orden; Tecnico 1–N Orden; Orden 1–N RepuestoUsado N–1 Repuesto.
- Migraciones con `dotnet ef` en el proyecto Servicios + `IDesignTimeDbContextFactory`. Al arrancar: `MigrateAsync()` y semilla si la base está vacía.
- **Repository + Unit of Work**: `IUnidadTrabajo` (expone `Ordenes`, `Equipos`, `Hoteles`, `Tecnicos`, `Repuestos` como interfaces `I…CD`; `GuardarAsync`) y `IUnidadTrabajoFactory`. Implementaciones `OrdenesCD`, `EquiposCD`, `HotelesCD`, `TecnicosCD`, `RepuestosCD`, `ReportesCD` (EF/LINQ), `ReportesAdoCD` (ADO.NET).
- **Vida del DbContext**: uno por operación de servicio, vía `IDbContextFactory` dentro de la unidad de trabajo (`await using`). Nunca compartido entre ventanas ni guardado en un ViewModel.
- **Solo lectura**: listados y reportes usan `AsNoTracking()` y proyectan a DTOs; los métodos de escritura cargan con seguimiento.
- **Cierre de orden** (`OrdenService.CerrarAsync`): una unidad de trabajo carga orden + equipo + repuestos → `orden.Cerrar(...)` (descuenta inventario en el dominio) → `GuardarAsync` (una transacción) → publica a `IEnumerable<IManejadorOrdenCerrada>` (**Observer**). Manejador inicial: `NotificadorHotelSimulado` (escribe en `notificaciones.log`). Evento 5 (auditoría) = un manejador nuevo + registro.
- Dinero: `decimal` en el dominio. **Riesgo conocido**: el proveedor SQLite de EF Core no suma `decimal` en la base. Se valida primero con una prueba; plan B: conversión a `double` o almacenar centavos (`long`). La decisión queda en la comparación EF/ADO.

## 8. Reportes (IReporteService → ReportesCD), por mes/año

1. **Horas por técnico**: órdenes cerradas en el período, `GroupBy` técnico, `Sum(HorasTrabajadas)`.
2. **Equipos con más fallas**: correctivas creadas en el período, `GroupBy` equipo, `Count`, top 10 desc.
3. **Costo de repuestos por hotel**: repuestos usados en órdenes cerradas en el período, agrupado por hotel, `Sum(Cantidad × CostoUnitario)`. Versión EF y versión ADO.NET (`SqliteCommand` parametrizado); prueba que ambas den igual.
4. **Órdenes vencidas**: no cerradas con `FechaLimite < ahora`, ordenadas por días de atraso.

Todas filtran, agrupan y agregan en SQL; en memoria solo se ordena/formatea lo ya agregado. Se comprueba con `ToQueryString()` y se documenta qué corre dónde y el efecto con 50 000 órdenes (índices sugeridos: `Ordenes(Estado, FechaLimite)`, `Ordenes(FechaCierre)`).

## 9. Presentación (WPF + MVVM)

- `MainWindow` con navegación por pestañas a tres vistas: **Órdenes**, **Equipos por hotel**, **Reportes**. `DataTemplate` VM→Vista; code-behind solo `InitializeComponent()`. Los ViewModels están en `ServiTec.Presentacion`; las vistas, en `ServiTec.Wpf`.
- `OrdenesViewModel`: lista con filtro por estado, crear orden (equipo, tipo, descripción → prioridad calculada), asignar técnico, iniciar, panel de cierre (horas, repuestos, temperatura si aplica).
- `EquiposPorHotelViewModel`: selector de hotel → equipos con tipo, próxima fecha de mantenimiento, trasladable/en taller.
- `ReportesViewModel`: selector mes/año → cuatro tablas.
- `ObservableObject`, `[ObservableProperty]`, `[RelayCommand]` async, clases `partial`. Errores del dominio se muestran en una propiedad `MensajeError` enlazada (sin `MessageBox` en el ViewModel). Indicador `EstaOcupado` durante operaciones.

## 10. Pruebas y verificación

- xUnit: transiciones de estado, certificación, temperatura obligatoria, stock insuficiente, próxima fecha por subtipo, calculadora de prioridad (incluida la regla del evento 2 como prueba de extensibilidad), los 4 reportes sobre SQLite en memoria (proveedor real), EF vs ADO iguales.
- `dotnet build` de toda la solución y `dotnet test` en la VM; ejecución de la app WPF por el autor en Windows.

## 11. Documentación (PDF)

Un documento con: diagrama de clases del dominio, diagrama de capas, respuestas A–G, tabla de eventos (6), 3 ADR (dominio: capacidades como interfaces + TPH… ver abajo), comparación EF/ADO con conclusión, y respuestas a las 7 preguntas de autoverificación como guion de defensa.

ADR propuestos:
1. **Dominio**: capacidades opcionales como interfaces, no métodos virtuales en `Equipo` (evento 1).
2. **Persistencia**: Repository + Unit of Work sobre `IDbContextFactory` con TPH (eventos 3 y 6).
3. **Prioridad**: reglas enchufables (Strategy) en lugar de `switch` (evento 2).

## 12. Decisiones tomadas por Claude (revisables)

- Reglas de negocio inventadas: niveles de prioridad, reglas iniciales, SLA, definición de falla y vencida, intervalos preventivos, qué es trasladable (acordado con el autor).
- Certificación única por técnico; contrato como enum; TPH; `TimeProvider`; inventario descontado dentro de la transacción de cierre y notificación como observador posterior al commit (si la notificación falla, la orden queda cerrada: costo declarado en ADR).
- Ubicación del código en la laptop: pendiente de que el autor indique la carpeta.

## 13. Pendiente para el constructor

Diseño visual de las vistas, datos semilla concretos (3 hoteles —uno por contrato—, ~15 equipos, 4 técnicos con una certificación vencida, ~8 repuestos, ~30 órdenes repartidas en estados y meses), herramienta para generar diagramas y el PDF.
