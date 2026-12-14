# 7. Presentación con WPF y MVVM (Bloque F)

## 7.1 Estructura

Tres vistas en `ServiTec.Wpf/Views/`, más `MainWindow` con navegación por pestañas (`TabControl`). Cada vista está enlazada a su ViewModel de `ServiTec.Presentacion/ViewModels/`.

| Vista (Wpf) | ViewModel (Presentacion) | Servicios que usa |
|---|---|---|
| `OrdenesView` | `OrdenesViewModel` | `IOrdenService`, `IEquipoService`, `ICatalogoService` |
| `EquiposPorHotelView` | `EquiposPorHotelViewModel` | `IEquipoService` |
| `ReportesView` | `ReportesViewModel` | `IReporteService` |
| `MainWindow` | `MainViewModel` (agrega las tres secciones, `EstaOcupado` global, `InicializarAsync`) | — |

## 7.2 Cómo se cumple cada requisito

| Requisito | Solución |
|---|---|
| CommunityToolkit.Mvvm | `ViewModelBase : ObservableObject`; clases `partial`; `[ObservableProperty]` (por ejemplo `_ordenSeleccionada`, `_horasCierre`); `[RelayCommand]` con `CanExecute` y `[NotifyCanExecuteChangedFor]` (por ejemplo `CerrarCommand` se reevalúa al cambiar `HorasCierre` o `OrdenSeleccionada`) |
| Operaciones asíncronas sin congelar | Todos los comandos de datos son `async Task` y llaman a servicios `async`; `ViewModelBase.EjecutarAsync` los envuelve con el indicador de ocupado y el manejo de errores |
| Indicador de ocupado | `EstaOcupado` es un contador de operaciones activas (no un `bool`, porque pueden solaparse); `MainViewModel.EstaOcupado` los agrega y alimenta la barra inferior |
| Errores de negocio sin `MessageBox` en el ViewModel | `EjecutarAsync` captura solo `ReglaNegocioException` y la deja en `MensajeError`; la vista la muestra en un recuadro. Cualquier otra excepción es un fallo real y sube al `DispatcherUnhandledException` de `App` |
| Cero lógica en el code-behind | Los code-behind de las tres vistas solo contienen `InitializeComponent()`; el de `MainWindow` recibe el `MainViewModel` inyectado y lo asigna a `DataContext` (sin lógica). La vista se elige con `DataTemplate DataType` en `App.xaml` |
| Carga inicial sin code-behind | `MainViewModel.InicializarAsync()` la invoca `App.OnStartup` tras mostrar la ventana |
| Respuestas obsoletas | Cambiar `FiltroEstado` o `HotelNueva` lanza una recarga (`AllowConcurrentExecutions = true`); `ActualizarOrdenesAsync` y `CargarEquiposDelHotelAsync` descartan el resultado si el filtro o el hotel cambió durante la consulta |
| Formatos en español | `LanguageProperty` con `es-DO` en el constructor de `App`; `StringFormat` `N2` y `dd/MM/yyyy HH:mm` |
| Lógica de dominio fuera de la vista | Los botones se habilitan con `PuedeAsignar`, `PuedeIniciar`, `PuedeCerrar` (ViewModel); la regla real (por ejemplo «técnico sin certificación») la aplica `OrdenTrabajo.Asignar` y vuelve como `MensajeError` |

Ejemplo (`OrdenesViewModel`):

```csharp
[RelayCommand(CanExecute = nameof(PuedeCerrar))]
private Task CerrarAsync() => EjecutarAsync(async () =>
{
    var id = OrdenSeleccionada!.Id;
    var repuestos = LineasRepuesto
        .Select(l => new RepuestoCantidadDto(l.Repuesto.Id, l.Cantidad))
        .ToList();
    var temperatura = MostrarTemperatura ? TemperaturaCierre : null;

    await _ordenService.CerrarAsync(new CierreOrdenDto(id, HorasCierre!.Value, repuestos, temperatura));

    Repuestos = await _catalogo.ListarRepuestosAsync();   // el cierre descontó inventario
    await ActualizarOrdenesAsync(id);
});
```

El ViewModel solo habla con DTOs: ve `OrdenResumenDto.RegistraTemperatura` (un `bool`) para decidir si muestra el campo de temperatura, no `is CamaraFrigorifica`. La decisión sobre qué equipos registran temperatura vive en el dominio y llega ya resuelta.

## 7.3 Preguntas del bloque

**¿Qué partes de la solución podría reutilizar la futura aplicación móvil sin cambios?**

| Pieza | Reutilizable | Observación |
|---|---|---|
| `ServiTec.Dominio` completo | Sí | Sin dependencias; reglas, estados, prioridad |
| `ServiTec.Presentacion` completo (ViewModels, `ViewModelBase`, `OpcionFiltroEstado`, `LineaRepuestoCierre`) | Sí | Apunta a `net9.0` sin `-windows`; ningún tipo de WPF |
| Contratos y DTOs (`Contratos/`) | Sí | Los ViewModels solo conocen esas interfaces y records |
| `ServiTec.Servicios` (implementaciones) | Sí si el móvil accede a la base; si no, se sustituye por clientes HTTP de los mismos contratos | Ver evento 4 |
| Pruebas de ViewModels (`OrdenesViewModelTests`, etc.) | Sí | Siguen valiendo para el móvil |
| `ServiTec.Wpf` (XAML, `App`, convertidor, estilos) | No | Es lo único específico de escritorio: vistas y raíz de composición |

**¿Por qué el ViewModel no debe conocer controles de WPF?**

1. **Pruebas.** Un ViewModel que usa `MessageBox`, `Dispatcher` o un control no se puede ejecutar fuera de una ventana. Los míos se prueban con servicios falsos y `FakeTimeProvider` en xUnit, en una máquina Linux sin WPF.
2. **Reutilización.** Si el ViewModel referencia `System.Windows`, no se puede llevar a la app móvil, que es justo el cambio anunciado.
3. **Separación de motivos de cambio.** Cambiar una vista (un `DataGrid` por una lista de tarjetas) no debe obligar a tocar la lógica de presentación, ni al revés.
4. **El compilador lo comprueba.** `ServiTec.Presentacion` no tiene referencia a WPF; no puede suceder aunque el autor lo intente.

## 7.4 Limitaciones declaradas

El XAML compila (también en Linux con `EnableWindowsTargeting`), pero la aplicación WPF solo se ejecuta en Windows: la verificación visual se hace en Visual Studio, no en el entorno de desarrollo Linux donde corren las pruebas. Riesgos conocidos, a verificar con la ventana *Output* de Visual Studio: la selección del `DataGrid` tras reemplazar `ItemsSource` (el ViewModel reselecciona por `Id`), el enlace de `TextBox` a `decimal?` con separador decimal `es-DO`, y los `StringFormat` sobre `DateOnly`. `OrdenesViewModel` es el ViewModel más grande (unas 260 líneas) porque concentra crear, asignar, iniciar y cerrar; si crece (por ejemplo, un flujo de técnico en móvil) se divide por caso de uso.

<div style="page-break-after: always"></div>
