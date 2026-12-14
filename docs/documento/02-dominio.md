# 2. Dominio (Bloque A)

## 2.1 Diagrama de clases (1/2): equipos, capacidades y contrato

`Equipo` es abstracta y solo contiene lo que **todos** los equipos tienen y hacen. Lo que algunos no pueden hacer (traslado, temperatura, certificación) son tres interfaces de capacidad. Los campos nulables (`UltimoMantenimiento`, `CertificacionVenceEl`) se omiten de los tipos del diagrama por legibilidad.

```mermaid
classDiagram
    class Hotel {
        +int Id
        +string Nombre
        +string Email
        +TipoContrato TipoContrato
    }
    class TipoContrato {
        <<enumeration>>
        Basico
        Premium
        GarantiaFabrica
    }
    class Equipo {
        <<abstract>>
        +int Id
        +string NumeroSerie
        +string Marca
        +string Ubicacion
        +DateOnly FechaInstalacion
        +DateOnly UltimoMantenimiento
        +string NombreTipo
        +ProximoMantenimiento() DateOnly
        #CalcularSiguiente(DateOnly fechaBase) DateOnly*
        +RegistrarMantenimiento(DateOnly fecha)
    }
    class AireAcondicionado {
        +bool EnTaller
        +EnviarAlTaller()
        +RetornarDelTaller()
    }
    class Caldera
    class Ascensor
    class CamaraFrigorifica {
        +decimal TemperaturaMinima
        +decimal TemperaturaMaxima
        +EsTemperaturaAceptable(decimal t) bool
    }
    class PlantaElectrica {
        +decimal HorasUsoDiario
    }
    class ITrasladable {
        <<interface>>
        +bool EnTaller
        +EnviarAlTaller()
        +RetornarDelTaller()
    }
    class IRegistraTemperatura {
        <<interface>>
        +decimal TemperaturaMinima
        +decimal TemperaturaMaxima
        +EsTemperaturaAceptable(decimal t) bool
    }
    class IRequiereCertificacion {
        <<interface>>
    }

    Hotel --> TipoContrato
    Hotel "1" --> "*" Equipo
    Equipo <|-- AireAcondicionado
    Equipo <|-- Caldera
    Equipo <|-- Ascensor
    Equipo <|-- CamaraFrigorifica
    Equipo <|-- PlantaElectrica
    AireAcondicionado ..|> ITrasladable
    CamaraFrigorifica ..|> IRegistraTemperatura
    Caldera ..|> IRequiereCertificacion
    Ascensor ..|> IRequiereCertificacion
```

## 2.2 Diagrama de clases (2/2): órdenes, repuestos y prioridad

```mermaid
classDiagram
    class OrdenTrabajo {
        +int Id
        +TipoOrden Tipo
        +EstadoOrden Estado
        +Prioridad Prioridad
        +DateTime FechaCreacion
        +DateTime FechaLimite
        +DateTime FechaCierre
        +decimal HorasTrabajadas
        +decimal TemperaturaRegistrada
        +EstaVencida(DateTime ahora) bool
        +Asignar(Tecnico t, DateOnly hoy)
        +Iniciar()
        +Cerrar(horas, repuestos, temperatura, ahora)
    }
    class Tecnico {
        +int Id
        +string Nombre
        +DateOnly CertificacionVenceEl
        +TieneCertificacionVigente(DateOnly hoy) bool
        +RenovarCertificacion(DateOnly venceEl)
    }
    class Repuesto {
        +string Codigo
        +string Nombre
        +decimal CostoUnitario
        +int Stock
        +HayStockPara(int n) bool
        +Descontar(int n)
    }
    class RepuestoUsado {
        +int Cantidad
        +decimal CostoUnitario
        +decimal Costo
    }
    class Equipo {
        <<abstract>>
    }
    class IReglaPrioridad {
        <<interface>>
        +Evaluar(Equipo e, TipoContrato c) Prioridad
    }
    class CalculadoraPrioridad {
        +Calcular(Equipo e, TipoContrato c) Prioridad
    }
    class ReglaPorTipoEquipo~TEquipo~ {
        +Evaluar(Equipo e, TipoContrato c) Prioridad
    }
    class ReglaPorContrato {
        +Evaluar(Equipo e, TipoContrato c) Prioridad
    }
    class PoliticaSla {
        <<static>>
        +PlazoPara(Prioridad p) TimeSpan
    }
    class EstadoOrden {
        <<enumeration>>
        Abierta
        Asignada
        EnProceso
        Cerrada
    }
    class Prioridad {
        <<enumeration>>
        Baja
        Media
        Alta
        Critica
    }

    OrdenTrabajo --> Equipo : EquipoId
    OrdenTrabajo --> Tecnico : TecnicoId 0..1
    OrdenTrabajo "1" *-- "*" RepuestoUsado
    RepuestoUsado --> Repuesto
    OrdenTrabajo --> EstadoOrden
    OrdenTrabajo --> Prioridad
    OrdenTrabajo ..> PoliticaSla : FechaLimite
    CalculadoraPrioridad o-- "*" IReglaPrioridad
    IReglaPrioridad <|.. ReglaPorTipoEquipo
    IReglaPrioridad <|.. ReglaPorContrato
    CalculadoraPrioridad ..> Equipo
```

`OrdenTrabajo` y `CalculadoraPrioridad` no se conocen entre sí: `OrdenService.CrearAsync` calcula la prioridad y se la pasa al constructor de la orden.

## 2.3 Dónde está cada comportamiento y por qué

| Comportamiento del relato | Dónde vive | Justificación |
|---|---|---|
| Datos de identificación (serie, marca, ubicación, fecha de instalación) | `Equipo` (campos con setter privado; validados en el constructor con `Validar.TextoObligatorio` y `Validar.Que`) | Todos los equipos los tienen, así que se heredan y se validan una sola vez |
| Mantenimiento preventivo | `Equipo.ProximoMantenimiento()` (concreto) + `protected abstract CalcularSiguiente(DateOnly)` | Es común a todos, pero «cada tipo calcula su próxima fecha de forma distinta». Template Method: el algoritmo (tomar `UltimoMantenimiento ?? FechaInstalacion` y proyectar) está en la base y el intervalo en cada subtipo (`Caldera` 180 días, `AireAcondicionado` 90, `CamaraFrigorifica` 30, `Ascensor` día 1 del mes siguiente, `PlantaElectrica` 250 horas según `HorasUsoDiario` con tope de 180 días) |
| Registrar que se hizo el mantenimiento | `Equipo.RegistrarMantenimiento(fecha)` (concreto, no virtual) | Idéntico para todos; valida que la fecha no sea anterior a la instalación ni al último registro |
| Traslado al taller | `ITrasladable` (`EnTaller`, `EnviarAlTaller()`, `RetornarDelTaller()`), implementada solo por `AireAcondicionado` | «Un ascensor o una planta eléctrica, obviamente, no» pueden trasladarse: no deben tener el método. `EquipoService.CambiarTallerAsync` responde con `ReglaNegocioException` si el equipo no es `ITrasladable` |
| Registro de temperatura | `IRegistraTemperatura` (rango mín/máx, `EsTemperaturaAceptable`), implementada por `CamaraFrigorifica`; la obligatoriedad se exige en `OrdenTrabajo.Cerrar` (`ValidarTemperatura`) | La capacidad (rango) pertenece al equipo; la obligación de registrarla «en cada visita» pertenece a la visita, es decir, a la orden |
| Certificación del técnico | `Tecnico.TieneCertificacionVigente(hoy)` y `Tecnico.RenovarCertificacion`; el equipo solo declara `IRequiereCertificacion` (interfaz marcador, sin miembros); la regla se aplica en `OrdenTrabajo.Asignar` | El dato (fecha de vencimiento) es del técnico; el requisito es del equipo (`Caldera`, `Ascensor`); cruzarlos es responsabilidad de quien asigna, o sea la orden. El relato dice «certificación vigente» en singular: una sola fecha por técnico |
| Estados de la orden | `OrdenTrabajo` con `EstadoOrden` (enum) y métodos guardianes `Asignar`, `Iniciar`, `Cerrar` (`ExigirEstado`) | Cuatro estados lineales: no justifican State (ver 4.6) |
| Cierre con horas y repuestos | `OrdenTrabajo.Cerrar(...)`; `Repuesto.Descontar(n)`; `RepuestoUsado` guarda el costo unitario del momento | El inventario baja dentro del dominio y en la misma transacción. Guardar el costo del momento evita que un cambio de precio altere el costo histórico del reporte |
| Vencida | `OrdenTrabajo.EstaVencida(ahora)` y `PoliticaSla.PlazoPara(prioridad)` | SLA: Crítica 4 h, Alta 24 h, Media 72 h, Baja 7 días. Vencida = no cerrada y `FechaLimite < ahora` |
| Prioridad | `IReglaPrioridad` y `CalculadoraPrioridad` | «Las reglas cambian a menudo»: ver ADR-3 |
| Contrato del hotel | `Hotel.TipoContrato` (enum) | El contrato no tiene comportamiento propio; sus efectos viven en las reglas de prioridad |

Todas las entidades tienen propiedades con `private set`, constructor público que valida y constructor privado vacío para EF Core. Los errores se lanzan como `ReglaNegocioException`, cuyo mensaje está redactado para la coordinadora y que la capa de presentación muestra tal cual.

## 2.4 Preguntas del bloque

**¿Qué comportamiento es común a todos los equipos y cuál no?**
Es común la identificación y el mantenimiento preventivo: `ProximoMantenimiento()` y `RegistrarMantenimiento()`. No es común el traslado (solo `AireAcondicionado`), el registro de temperatura (solo `CamaraFrigorifica`) y la exigencia de certificación (solo `Caldera` y `Ascensor`). `PlantaElectrica` no implementa ninguna capacidad y es válida: tiene solo lo común más su dato propio `HorasUsoDiario`.

**¿Qué ocurriría si un tipo de equipo no pudiera cumplir una operación de su clase base?**
Sería una violación del principio de sustitución de Liskov. Si `EnviarAlTaller()` estuviera en `Equipo`, `Ascensor` tendría que lanzar `NotSupportedException` o no hacer nada, y cada llamador tendría que preguntar `if (equipo is Ascensor)` antes de llamar, que es lo que la herencia debía evitar. En mi diseño la pregunta no se presenta: `Equipo` solo declara operaciones que los cinco subtipos cumplen (la prueba `EquipoTests` verifica el cálculo de los cinco). Las operaciones que no todos cumplen no existen en la base, y el compilador impide llamarlas sobre un `Ascensor`.

**¿Por qué abstracto, virtual o interfaz en cada caso?**

| Caso | Elección | Razón |
|---|---|---|
| `CalcularSiguiente` y `NombreTipo` | Método/propiedad **abstracta** | Todos los equipos deben tenerlos y no existe un valor por defecto razonable. Si se crea un `Dron` y se olvida el intervalo, no compila |
| `ProximoMantenimiento`, `RegistrarMantenimiento` | **Concreto, no virtual** | Comportamiento común que ningún subtipo debe cambiar; el único punto de variación es `CalcularSiguiente` |
| Traslado, temperatura, certificación | **Interfaz** | Son capacidades opcionales y ortogonales: un equipo puede tener ninguna, una o varias, y C# no tiene herencia múltiple de clases |
| Método **virtual** | No se usa | Habría sido adecuado para un comportamiento por defecto que algunos subtipos sobrescriben; el relato no describe ninguno. Añadirlo «por si acaso» sería diseño especulativo |

## 2.5 Limitaciones declaradas

- `AireAcondicionado` implementa `EnTaller`, `EnviarAlTaller()` y `RetornarDelTaller()` directamente. Un segundo equipo trasladable (el dron del evento 1) repetiría esas líneas; la corrección sería extraer un componente o clase intermedia cuando aparezca el segundo caso, no antes.
- `OrdenTrabajo` consulta las capacidades con `is IRequiereCertificacion` / `is IRegistraTemperatura`. Es una pregunta por capacidad, no por tipo concreto, y por eso un nuevo tipo no la toca; aun así es una pregunta de tipo en tiempo de ejecución.
- `EsTemperaturaAceptable` existe y está probada, pero `OrdenTrabajo.Cerrar` solo exige que la temperatura se registre; no rechaza una temperatura fuera de rango (el relato pide registrarla, no bloquear el cierre).

<div style="page-break-after: always"></div>
