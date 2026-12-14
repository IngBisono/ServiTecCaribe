# 1. Arquitectura

## 1.1 Visión general

La solución (`ServiTec.sln`) tiene cinco proyectos. Cuatro forman las capas de la aplicación y uno contiene las pruebas.

| Proyecto | Target | Contenido | Referencias |
|---|---|---|---|
| `ServiTec.Dominio` | net9.0 | Entidades (`Equipo` y subtipos, `Hotel`, `Tecnico`, `Repuesto`, `OrdenTrabajo`, `RepuestoUsado`), interfaces de capacidad, reglas de prioridad (`IReglaPrioridad`, `CalculadoraPrioridad`), `PoliticaSla` | Ninguna |
| `ServiTec.Servicios` | net9.0 | Contratos y DTOs (`Contratos/`), servicios (`OrdenService`, `EquipoService`, `CatalogoService`, `ReporteService`), acceso a datos (`Datos/*CD`, `UnidadTrabajo`, `ServiTecDbContext`, migraciones), eventos (`IManejadorOrdenCerrada`), `AddServiTec` | Dominio, EF Core + SQLite |
| `ServiTec.Presentacion` | net9.0 | Todos los ViewModels (`MainViewModel`, `OrdenesViewModel`, `EquiposPorHotelViewModel`, `ReportesViewModel`, `ViewModelBase`) | Servicios, CommunityToolkit.Mvvm |
| `ServiTec.Wpf` | net9.0-windows | `App` (raíz de composición), `MainWindow`, vistas XAML, convertidor, estilos | Presentacion, Servicios |
| `ServiTec.Pruebas` | xUnit | Dominio, reglas, reportes sobre SQLite real en memoria, ViewModels con servicios falsos (`ServiciosFalsos`) | Dominio, Servicios, Presentacion |

## 1.2 Diagrama de capas

```mermaid
flowchart TD
    W["ServiTec.Wpf<br/>net9.0-windows<br/>App, MainWindow, Views XAML"]
    P["ServiTec.Presentacion<br/>net9.0<br/>ViewModels (MVVM Toolkit)"]
    S["ServiTec.Servicios<br/>net9.0<br/>Contratos, Servicios, Datos *CD,<br/>DbContext, migraciones"]
    D["ServiTec.Dominio<br/>net9.0<br/>Entidades, reglas, capacidades"]
    EF[("EF Core + SQLite<br/>solo aqui")]
    T["ServiTec.Pruebas<br/>xUnit"]

    W --> P
    W -->|"solo AddServiTec()"| S
    P --> S
    S --> D
    S --> EF
    T -.-> D
    T -.-> S
    T -.-> P
```

Lectura del diagrama: las flechas continuas son referencias de proyecto. La flecha de `Wpf` a `Servicios` existe únicamente para que `App.xaml.cs` invoque `services.AddServiTec(opciones)`; `Wpf` no usa ningún tipo de EF Core. `EF Core` aparece solo debajo de `Servicios`.

## 1.3 Reglas de dependencia

1. **Una sola dirección:** `Wpf → Presentacion → Servicios → Dominio`. El dominio no conoce persistencia, servicios ni interfaz.
2. **Solo `ServiTec.Servicios` referencia EF Core y `Microsoft.Data.Sqlite`** (verificable en su `.csproj`: `Microsoft.EntityFrameworkCore.Sqlite`). Los demás proyectos no tienen el paquete, así que un `using Microsoft.EntityFrameworkCore` fuera de Servicios no compila.
3. **`ServiTecDbContext`, las interfaces `I…CD` y las implementaciones `*CD` son `internal`.** Fuera de Servicios no se pueden nombrar. Lo único público de la capa son los contratos (`IOrdenService`, `IEquipoService`, `ICatalogoService`, `IReporteService`), los DTOs (records inmutables), `IManejadorOrdenCerrada`/`OrdenCerradaEvento`, `IInicializadorBaseDatos` y `AddServiTec`. `ServiTec.Pruebas` accede a lo interno con `InternalsVisibleTo`.
4. **Los ViewModels dependen de interfaces** (`IOrdenService`…), de `TimeProvider` y de DTOs. Los recibe por constructor y los crea el contenedor de `Microsoft.Extensions.DependencyInjection` configurado en `App.ConstruirProveedor()`.
5. **El tiempo se inyecta** (`TimeProvider`), de modo que SLA, órdenes vencidas y fechas de mantenimiento se prueban con `FakeTimeProvider`.

## 1.4 Por qué cinco proyectos: `Presentacion` separado de `Wpf`

La separación `Presentacion` / `Wpf` es la decisión menos obvia y tiene dos razones ligadas a los cambios anunciados:

- **La app móvil.** `ServiTec.Presentacion` apunta a `net9.0` (sin `-windows`). La aplicación móvil reutilizará los ViewModels sin cambios y solo escribirá sus vistas y su raíz de composición. Si los ViewModels vivieran en el proyecto WPF, quedarían atados a `net9.0-windows`.
- **El compilador hace cumplir MVVM.** Un ViewModel en un proyecto sin referencia a WPF no puede usar `MessageBox`, `Dispatcher` ni controles; no depende de la disciplina del autor. El criterio «lógica de negocio en el code-behind anula el criterio» queda cubierto por construcción: los code-behind de `OrdenesView`, `EquiposPorHotelView` y `ReportesView` solo llaman a `InitializeComponent()`, y el de `MainWindow` además recibe el `MainViewModel` por constructor y lo asigna a `DataContext`, sin lógica.

**Costo:** un proyecto más que mantener y una referencia de `Wpf` a `Servicios` que existe solo para la composición. Se acepta porque ambos cambios (móvil y control del compilador) son anunciados o exigidos.

## 1.5 Alternativas de arquitectura descartadas

| Alternativa | Por qué no |
|---|---|
| Servicios con `DbContext` directo (sin `*CD`) | Mezcla reglas y consultas en el mismo método; no deja punto único donde cambiar de proveedor |
| Proyecto `Datos` separado | Sacaría EF Core de la capa de servicio, que el enunciado prohíbe expresamente (anula el criterio) |
| ViewModels dentro de `Wpf` | Impide reutilizarlos en móvil y deja de comprobar MVVM en compilación |

<div style="page-break-after: always"></div>
