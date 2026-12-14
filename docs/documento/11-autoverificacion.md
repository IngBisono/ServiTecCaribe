# 11. Preguntas de autoverificación

Respuestas cortas y directas sobre esta solución, a modo de guion de defensa.

## 1. ¿Hay algún tipo de equipo en su diseño que herede una operación que no puede realizar?

No. `Equipo` solo declara lo que los cinco subtipos cumplen: `ProximoMantenimiento()` (cada uno aporta `CalcularSiguiente`), `RegistrarMantenimiento()`, `NombreTipo` y los datos de identificación. El traslado, la temperatura y la certificación son interfaces (`ITrasladable`, `IRegistraTemperatura`, `IRequiereCertificacion`) que implementan solo `AireAcondicionado`, `CamaraFrigorifica`, y `Caldera` y `Ascensor`. `PlantaElectrica` no implementa ninguna y es válida. Un ascensor no tiene `EnviarAlTaller()`: no compila. Si alguien pregunta por el servicio, `EquipoService.CambiarTallerAsync` devuelve una `ReglaNegocioException` si el equipo no es `ITrasladable`. Defecto honesto: las comprobaciones de capacidad son `is` en tiempo de ejecución dentro de `OrdenTrabajo`.

## 2. Si se elimina el contrato Garantía de fábrica, ¿qué clases desaparecen y cuáles no se tocan?

**Ninguna clase desaparece.** Desaparece el valor `TipoContrato.GarantiaFabrica` y la línea `new ReglaPorContrato(TipoContrato.GarantiaFabrica, Prioridad.Media)` de `ReglasPrioridadIniciales`. `ReglaPorContrato` sigue existiendo, porque es genérica: recibe el contrato como parámetro. Se tocan también el hotel de ejemplo de `DatosSemilla` y las pruebas que usan el valor (`CalculadoraPrioridadTests`, `EquipoCatalogoServiceTests`). **Cuidado con los datos:** como el contrato se guarda como texto (`HasConversion<string>()`), una base con hoteles en `'GarantiaFabrica'` fallaría al leer; antes hay que migrar esos hoteles a otro contrato. **No se tocan:** la jerarquía de `Equipo`, `OrdenTrabajo`, `CalculadoraPrioridad`, `IReglaPrioridad`, `PoliticaSla`, `OrdenService`, los `*CD` (salvo la semilla) ni los ViewModels y vistas. Esa es la razón de que el contrato sea un enum y no una jerarquía: no tiene comportamiento propio.

## 3. ¿Sus ViewModels crean sus propias dependencias o las reciben? ¿Qué consecuencias tiene cada opción?

Las reciben por constructor (`OrdenesViewModel(IOrdenService, IEquipoService, ICatalogoService)`); las crea el contenedor de `Microsoft.Extensions.DependencyInjection` en `App.ConstruirProveedor()`. Consecuencias de recibirlas: se prueban con servicios falsos (`ServiciosFalsos`) y `FakeTimeProvider` sin base de datos ni WPF; la app móvil inyecta otras implementaciones; migrar a SQL Server no los toca. Si las crearan con `new`: quedarían atados a la clase concreta y a SQLite, no se podrían probar sin base de datos y habría que reescribirlos para el móvil. El costo de recibirlas es el contenedor y que el grafo de dependencias deja de leerse en un solo lugar.

## 4. ¿Qué ocurriría con los datos en pantalla si dos ventanas compartieran el mismo DbContext?

Se mezclarían. El `DbContext` mantiene un seguimiento de entidades: una consulta devuelve la instancia que ya tiene en memoria, no los valores nuevos de la base, así que una ventana vería datos obsoletos aunque la otra ya los cambiara. Los cambios pendientes de una ventana se guardarían con el `SaveChanges` de la otra. Además, `DbContext` no es seguro entre hilos y los comandos asíncronos de las dos ventanas se solaparían. En mi solución no puede ocurrir por construcción: el contexto vive una operación de servicio (`UnidadTrabajoFactory.Crear()` con `await using`), es `internal` y los ViewModels solo ven DTOs.

## 5. ¿Qué diferencia hay, en el SQL generado, entre filtrar antes y después de `ToListAsync()`?

Antes, el filtro viaja en el SQL (`WHERE o.Estado = 'Cerrada' AND o.FechaCierre >= @desde …`) y la base devuelve solo las filas necesarias, usando índices. Después, el SQL no tiene `WHERE`: es un `SELECT` de toda la tabla; las filas viajan a memoria, EF las materializa y el filtro corre en LINQ to Objects. Con 50 000 órdenes, la diferencia es entre devolver cientos de filas y devolver todas. En mi código todos los filtros y agregaciones de los reportes ocurren antes de `ToListAsync()` (`ReportesCD`). La excepción acotada y declarada: `EquiposCD.ListarPorHotelAsync` filtra por hotel en SQL y luego calcula `ProximoMantenimiento()` en memoria, porque es lógica de dominio que SQL no puede evaluar, sobre los equipos de un solo hotel.

## 6. ¿Qué clase de su solución conoce a la vez la base de datos y la interfaz? Si existe, ¿qué principio viola?

Ninguna conoce ambas a la vez. `ServiTecDbContext` y los `*CD` son `internal` en Servicios y no referencian WPF; los ViewModels y las vistas solo conocen interfaces de servicio y DTOs, y `Wpf` no referencia EF. La clase más cercana es `App` (`ServiTec.Wpf/App.xaml.cs`), que es la raíz de composición: conoce la ruta del archivo `servitec.db` y la cadena de conexión, y construye el contenedor, pero no usa ningún tipo de EF Core y no ejecuta consultas; esa clase tiene que conocer todas las capas, que es lo que pide DIP para poder inyectar. Reconozco que `App` también muestra `MessageBox` (fallo de arranque y manejador global de excepciones): es aceptable en el punto de entrada, pero ahí no debe crecer lógica.

## 7. ¿Qué decisión de su diseño sería la más costosa de revertir dentro de un año, y por qué?

La combinación **TPH con discriminador por nombre de clase** más **enums guardados como texto**. Dentro de un año habrá datos en producción con `TipoEquipo = 'Caldera'` y estados como `'Cerrada'`; cambiar a TPT, renombrar un subtipo o reordenar valores obliga a migraciones de datos sobre una tabla en uso y a revisar los reportes que dependen de esa forma. Un cambio de código es barato; uno de datos, no. La segunda más costosa son los contratos y DTOs de `Servicios/Contratos`: cuando la app móvil los consuma por la red, cambiarlos rompe versiones ya instaladas en los teléfonos de los técnicos. En cambio, la decisión de repositorios y unidad de trabajo es relativamente barata de revertir: es una capa interna que se puede eliminar sin tocar el dominio ni la presentación.

<div style="page-break-after: always"></div>
