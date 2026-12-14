# 10. Registro de decisiones arquitectónicas (ADR)

## ADR-1 — Las capacidades opcionales de los equipos son interfaces y el mantenimiento preventivo es un Template Method

**Contexto.** El relato dice que «todos los equipos reciben mantenimiento preventivo, pero cada tipo calcula su próxima fecha de forma distinta», que «algunos equipos pequeños pueden trasladarse al taller; un ascensor o una planta eléctrica, obviamente, no», que «las cámaras frigoríficas deben registrar la temperatura en cada visita» y que «los ascensores y las calderas solo pueden ser atendidos por técnicos con certificación vigente». Gerencia anuncia «la incorporación de nuevos tipos de equipo».

**Alternativas consideradas.**
1. *Métodos virtuales en `Equipo`* (`EnviarAlTaller()`, `RegistrarTemperatura()`, `RequiereCertificacion`) que los subtipos que no pueden cumplir sobrescriben lanzando `NotSupportedException` o sin hacer nada. **Es la más tentadora**: una sola clase base, el código que recorre equipos llama a todo sin preguntar tipos.
2. *Jerarquía profunda* (`EquipoTrasladable`, `EquipoConTemperatura`, …) que combina capacidades por herencia: imposible para un equipo con dos capacidades (por ejemplo una futura cámara trasladable), porque C# no tiene herencia múltiple de clases.
3. *Una enumeración o banderas de capacidades* dentro de `Equipo` con `if` en cada operación: añade un tipo nuevo editando condicionales en varias clases.

**Decisión.** `Equipo` es abstracta y contiene solo lo que todos los equipos tienen y hacen: identificación y mantenimiento preventivo (`ProximoMantenimiento()` como Template Method con `CalcularSiguiente` abstracto; `RegistrarMantenimiento()` concreto). Las capacidades son tres interfaces en `Dominio/Equipos/Capacidades`: `ITrasladable`, `IRegistraTemperatura` e `IRequiereCertificacion` (marcador). `OrdenTrabajo.Asignar` y `OrdenTrabajo.Cerrar` consultan la capacidad, no el tipo concreto. `EquipoService.CambiarTallerAsync` responde con `ReglaNegocioException` si el equipo no es `ITrasladable`.

**Consecuencias positivas.** Ningún subtipo hereda una operación que no puede cumplir (Liskov). Un tipo nuevo (el dron del evento 1) es una clase que hereda de `Equipo` e implementa `ITrasladable`, más una línea en `EquipoConfiguration`; el compilador obliga a definir su intervalo de mantenimiento. `EquiposCD`, los servicios y los ViewModels no cambian.

**Consecuencias negativas.**
- Las consultas de capacidad son comprobaciones de tipo en tiempo de ejecución (`equipo is IRequiereCertificacion`); no hay un único lugar donde ver «qué hace un equipo», y un olvido no lo detecta el compilador.
- Una interfaz no aporta implementación: `AireAcondicionado` implementa `EnTaller`, `EnviarAlTaller()` y `RetornarDelTaller()` por sí misma, y el dron repetiría el código hasta que se extraiga un componente compartido.
- La interfaz marcador `IRequiereCertificacion` no tiene miembros: la regla vive en `OrdenTrabajo.Asignar`, así que el equipo «declara» y la orden «aplica». Es más difícil de descubrir que un método.
- Template Method acopla cada subtipo a la base: si el cálculo dependiera de datos de configuración (intervalos editables por contrato), habría que cambiar a Strategy.

**Evento relacionado.** 1 (nuevo tipo de equipo: dron).

---

## ADR-2 — La persistencia usa Repository + Unit of Work sobre `IDbContextFactory`, con TPH para la jerarquía de equipos y un `DbContext` por operación

**Contexto.** El enunciado prohíbe el acceso a EF Core fuera de la capa de servicio. El relato dice que, al cerrar una orden, «hay que avisar al hotel y actualizar el inventario de repuestos», y la gerencia anuncia «la posible migración de SQLite a SQL Server» y nuevos tipos de equipo. Los reportes de fin de mes recorren todos los equipos.

**Alternativas consideradas.**
1. *Servicios con `DbContext` directo* (sin repositorios). **La más tentadora**: menos clases y EF ya implementa Repository y Unit of Work. Se descarta porque mezcla reglas y consultas en el servicio y deja a cada método con su propio `Include`.
2. *Un `DbContext` compartido por ventana o por aplicación.* Mantiene datos obsoletos, no es seguro entre hilos y mezcla cambios de operaciones distintas en un solo `SaveChanges`.
3. *TPT (tabla por tipo) en lugar de TPH.* Modelo normalizado sin columnas nulas, pero los reportes que recorren todos los equipos necesitan uniones a cinco tablas.
4. *Proyecto `Datos` separado.* Saca EF Core de la capa de servicio.

**Decisión.** `IUnidadTrabajoFactory` crea, por operación de servicio, una `UnidadTrabajo` que posee un `ServiTecDbContext` obtenido de `IDbContextFactory` y expone los repositorios `OrdenesCD`, `EquiposCD`, `HotelesCD`, `TecnicosCD` y `RepuestosCD` sobre ese contexto; `GuardarAsync` confirma todo en una transacción y `DisposeAsync` libera el contexto. Los reportes (`ReportesCD`, `ReportesAdoCD`) crean su propio contexto de solo lectura. La jerarquía de equipos usa TPH: una tabla `Equipos` con discriminador `TipoEquipo`. Todo es `internal` en `ServiTec.Servicios`.

**Consecuencias positivas.** El cierre (orden, inventario y repuestos usados) es una transacción. Migrar a SQL Server toca la configuración del proveedor, no el dominio ni los servicios (evento 3). Un tipo nuevo es una migración con columnas nulables. Los reportes recorren una sola tabla de equipos. Ningún `DbContext` es visible fuera de la capa.

**Consecuencias negativas.**
- Unas diez clases e interfaces (`I…CD`, `*CD`, `UnidadTrabajo`, su fábrica) donde EF ya ofrece lo equivalente; cada consulta nueva exige decidir su `*CD`.
- TPH deja columnas nulas (`EnTaller`, `TemperaturaMinima`, `TemperaturaMaxima`, `HorasUsoDiario`) y no permite `NOT NULL` en las propiedades obligatorias de un subtipo: la garantía vive en el constructor del dominio, no en el esquema.
- El discriminador guarda el nombre de la clase C#: renombrar un subtipo es una migración de datos.
- Un contexto por operación pierde el caché de seguimiento entre llamadas (se relee de la base) y exige cargar explícitamente lo que cada operación necesita (`ObtenerParaCerrarAsync`).
- Con un observador posterior al commit (sección 4.5), si el aviso al hotel falla la orden queda cerrada sin aviso; no hay reintento ni *outbox*.
- El descuento de stock no usa control de concurrencia optimista: dos cierres simultáneos del mismo repuesto podrían competir. Se acepta porque hay un solo centro de coordinación.

**Evento relacionado.** 3 (migración a SQL Server); también 6 (volumen).

---

## ADR-3 — La prioridad se calcula con reglas enchufables (Strategy) en lugar de un `switch` por tipo de equipo y contrato

**Contexto.** El relato dice: «la prioridad de una orden depende del tipo de equipo y del contrato del hotel. Las reglas cambian a menudo y la gerencia quiere añadir nuevas sin “tocar todo”». El sistema anterior las resolvía con un `switch` de unas 200 líneas en `GestorOrdenes`.

**Alternativas consideradas.**
1. *`switch` o `if` anidados por tipo × contrato* en un método. **La más tentadora**: 15 combinaciones hoy caben en una tabla, y se lee de un vistazo. Se descarta porque cada regla nueva edita la misma función y arriesga las existentes.
2. *Polimorfismo en `Equipo` y `Hotel`* (`equipo.PrioridadPara(contrato)`): reparte las reglas por la jerarquía, pero hace que una regla que cruza dos dimensiones (Premium con caldera) pertenezca a la vez a dos clases.
3. *Reglas en una tabla de base de datos*: editable en ejecución, pero introduce un lenguaje de reglas que nadie pidió.

**Decisión.** `IReglaPrioridad` con `Prioridad? Evaluar(Equipo, TipoContrato)`; `ReglaPorTipoEquipo<TEquipo>` y `ReglaPorContrato` como reglas genéricas; `CalculadoraPrioridad` toma el máximo de las que aplican, o `Media` si ninguna. `ReglasPrioridadIniciales.Crear()` lista las reglas vigentes. `OrdenService.CrearAsync` calcula la prioridad y la pasa al constructor de `OrdenTrabajo`; `PoliticaSla` convierte la prioridad en plazo.

**Consecuencias positivas.** El evento 2 (Premium + caldera → crítica) es una clase nueva y una línea; la calculadora y las demás reglas no cambian. Cada regla se prueba sola. Quitar un contrato elimina su regla sin tocar nada más.

**Consecuencias negativas.**
- Las reglas quedan repartidas en varias clases; saber por qué una orden salió `Alta` exige evaluar todas, no leer un bloque.
- «Gana la máxima» es una política fija en `CalculadoraPrioridad`: una regla que quiera *bajar* una prioridad no cabe sin modificar la calculadora.
- El orden y la precedencia entre reglas no se expresan; si dos reglas debieran combinarse (suma, excepciones), el diseño tendría que cambiar.
- Las reglas viven en código: cambiarlas exige compilar y desplegar; la gerencia no las edita sola.
- Es más indirección que un `switch` para solo cinco reglas; el patrón se paga solo si las reglas de verdad siguen cambiando.
- La prioridad se fija al crear la orden: un cambio de reglas no recalcula las órdenes existentes.

**Evento relacionado.** 2 (regla Premium con calderas).

<div style="page-break-after: always"></div>
