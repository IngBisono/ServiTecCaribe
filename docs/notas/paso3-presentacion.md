# Paso 3 — Presentación (WPF + MVVM): notas

## 1. Estructura

- `ServiTec.Presentacion` (net9.0): todos los ViewModels, `CommunityToolkit.Mvvm` 8.4.2. Sin `-windows`, así que no puede referenciar WPF.
- `ServiTec.Wpf` (net9.0-windows): `App` (raíz de composición), `MainWindow`, `Views/` (code-behind solo `InitializeComponent()`), convertidor y estilos. No referencia EF Core.

## 2. Cómo se resolvió cada requisito del bloque F

| Requisito | Solución |
|---|---|
| MVVM con `ObservableObject`, `[ObservableProperty]`, `[RelayCommand]` | Clases `partial`, comandos async con `CanExecute` y `[NotifyCanExecuteChangedFor]`. |
| Errores de negocio sin `MessageBox` en el ViewModel | `ViewModelBase.EjecutarAsync` atrapa solo `ReglaNegocioException` y la deja en `MensajeError`; la vista la muestra en un recuadro rojo. Las demás excepciones suben a `DispatcherUnhandledException` de `App`. |
| Indicador de ocupado | `EstaOcupado` (contador de operaciones activas); `MainViewModel.EstaOcupado` lo agrega y alimenta la barra inferior. |
| VM → Vista sin código | `DataTemplate DataType` en `App.xaml`; `TabControl` con `ContentControl` enlazado a cada sección. |
| Carga inicial sin code-behind ni dependencias extra | `MainViewModel.InicializarAsync()` la invoca `App` tras mostrar la ventana. |
| Desacoplar VM de servicios | Solo interfaces de `Contratos` y `TimeProvider` por constructor; ningún VM crea dependencias. |
| Filtro, selección y recarga | Cambiar `FiltroEstado`, `HotelNueva` o `HotelSeleccionado` lanza el comando de carga correspondiente (con ejecución concurrente permitida y descarte de resultados obsoletos). |
| Formatos en español | `LanguageProperty` con `es-DO` en el constructor de `App`; `StringFormat` `N2` y `dd/MM/yyyy HH:mm`. |
| Composición | `App.OnStartup` arma el contenedor, inicializa la base antes de mostrar la ventana (si falla: mensaje y cierre) y libera el proveedor en `OnExit`. |

## 3. Reutilizable por la app móvil

Todo `ServiTec.Presentacion` (ViewModels, `OpcionFiltroEstado`, `LineaRepuestoCierre`, `OpcionMes`) y, por debajo, Servicios y Dominio. Solo cambian las vistas y la raíz de composición. Los ViewModels son probables con servicios falsos y un `FakeTimeProvider` (`InternalsVisibleTo ServiTec.Pruebas`).

## 4. Riesgos del XAML no verificado en ejecución

El XAML compila en Linux, pero no se ejecutó. Los errores de binding solo aparecen en la ventana *Output* de Visual Studio en tiempo de ejecución.

- Selección del `DataGrid` al reemplazar `ItemsSource`: WPF pone `null` en `OrdenSeleccionada` y el VM la re-selecciona por Id; comprobar que la fila queda seleccionada tras asignar, iniciar o cerrar.
- `TextBox` enlazados a `decimal?` / `int` con `UpdateSourceTrigger=PropertyChanged` (escribir `1.` o dejar vacío) y separador decimal de `es-DO`.
- `StringFormat` sobre `DateOnly` y `DateOnly?` en las columnas de equipos; `TargetNullValue='-'`.
- Resalte de fila vencida frente al resalte de selección (`RowStyle` con `DataTrigger` y `Trigger`).
- `ComboBox` de mes con `SelectedValue`/`SelectedValuePath` frente a `ItemsSource`.
- Recursos `StaticResource` de `App.xaml` usados desde los UserControls (no se ven en el diseñador).
- Un fallo de `InicializarAsync` tras mostrar la ventana llega al manejador global, no al de arranque.
