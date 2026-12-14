using ServiTec.Dominio.Comun;
using ServiTec.Dominio.Ordenes;
using ServiTec.Presentacion.ViewModels;
using ServiTec.Servicios.Contratos;

namespace ServiTec.Pruebas.Presentacion;

public class OrdenesViewModelTests
{
    private readonly OrdenServiceFalso _ordenes = new();
    private readonly EquipoServiceFalso _equipos = new();
    private readonly CatalogoServiceFalso _catalogo = new();

    private OrdenesViewModel Crear() => new(_ordenes, _equipos, _catalogo);

    private async Task<OrdenesViewModel> ConOrdenSeleccionadaAsync(EstadoOrden estado, bool registraTemperatura = false)
    {
        _ordenes.Ordenes.Add(DatosVm.Orden(1, estado, registraTemperatura));
        _ordenes.Ordenes.Add(DatosVm.Orden(2, EstadoOrden.Cerrada));
        _catalogo.Repuestos.Add(DatosVm.Repuesto(10, "Filtro", 15m));
        _catalogo.Repuestos.Add(DatosVm.Repuesto(11, "Correa", 3m));

        var vm = Crear();
        await vm.CargarCommand.ExecuteAsync(null);
        vm.OrdenSeleccionada = vm.Ordenes.Single(o => o.Id == 1);
        return vm;
    }

    [Fact]
    public async Task Cargar_llena_hoteles_tecnicos_repuestos_y_ordenes_con_filtro_todas()
    {
        _equipos.Hoteles.Add(DatosVm.Hotel(1));
        _catalogo.Tecnicos.Add(DatosVm.Tecnico(1));
        _catalogo.Repuestos.Add(DatosVm.Repuesto(10));
        _ordenes.Ordenes.Add(DatosVm.Orden(1, EstadoOrden.Abierta));
        _ordenes.Ordenes.Add(DatosVm.Orden(2, EstadoOrden.Cerrada));

        var vm = Crear();
        await vm.CargarCommand.ExecuteAsync(null);

        Assert.Equal("Todas", vm.FiltroEstado.Etiqueta);
        Assert.Null(vm.FiltroEstado.Estado);
        Assert.Single(vm.Hoteles);
        Assert.Single(vm.Tecnicos);
        Assert.Single(vm.Repuestos);
        Assert.Equal([1, 2], vm.Ordenes.Select(o => o.Id));
    }

    [Fact]
    public async Task Cambiar_el_filtro_de_estado_recarga_solo_las_ordenes_de_ese_estado()
    {
        _ordenes.Ordenes.Add(DatosVm.Orden(1, EstadoOrden.Abierta));
        _ordenes.Ordenes.Add(DatosVm.Orden(2, EstadoOrden.Cerrada));
        var vm = Crear();
        await vm.CargarCommand.ExecuteAsync(null);

        vm.FiltroEstado = vm.OpcionesFiltro.Single(o => o.Etiqueta == "Abiertas");

        Assert.Equal([1], vm.Ordenes.Select(o => o.Id));
        Assert.Equal(EstadoOrden.Abierta, _ordenes.FiltrosConsultados[^1]);
    }

    [Fact]
    public void Crear_no_se_puede_ejecutar_sin_equipo()
    {
        var vm = Crear();
        vm.DescripcionNueva = "Fuga de agua";

        Assert.False(vm.CrearCommand.CanExecute(null));
    }

    [Fact]
    public void Crear_no_se_puede_ejecutar_sin_descripcion_ni_con_solo_espacios()
    {
        var vm = Crear();
        vm.EquipoNueva = DatosVm.Equipo(5, 1);

        Assert.False(vm.CrearCommand.CanExecute(null));

        vm.DescripcionNueva = "   ";
        Assert.False(vm.CrearCommand.CanExecute(null));
    }

    [Fact]
    public async Task Crear_envia_los_datos_correctos_y_limpia_el_formulario()
    {
        var hotel = DatosVm.Hotel(1);
        var equipo = DatosVm.Equipo(5, hotel.Id);
        _equipos.Hoteles.Add(hotel);
        _equipos.Equipos.Add(equipo);
        var vm = Crear();
        vm.HotelNueva = hotel;
        vm.EquipoNueva = equipo;
        vm.TipoNueva = TipoOrden.Preventiva;
        vm.DescripcionNueva = "  Fuga de agua  ";
        Assert.True(vm.CrearCommand.CanExecute(null));

        await vm.CrearCommand.ExecuteAsync(null);

        Assert.Equal(new NuevaOrdenDto(5, TipoOrden.Preventiva, "Fuga de agua"), Assert.Single(_ordenes.OrdenesCreadas));
        Assert.Null(vm.HotelNueva);
        Assert.Null(vm.EquipoNueva);
        Assert.Equal(TipoOrden.Correctiva, vm.TipoNueva);
        Assert.Equal(string.Empty, vm.DescripcionNueva);
        Assert.False(vm.CrearCommand.CanExecute(null));
        Assert.Equal(100, vm.OrdenSeleccionada?.Id);
    }

    [Fact]
    public async Task Iniciar_solo_se_habilita_con_la_orden_asignada()
    {
        _ordenes.Ordenes.Add(DatosVm.Orden(1, EstadoOrden.Abierta));
        _ordenes.Ordenes.Add(DatosVm.Orden(2, EstadoOrden.Asignada));
        _ordenes.Ordenes.Add(DatosVm.Orden(3, EstadoOrden.EnProceso));
        var vm = Crear();
        await vm.CargarCommand.ExecuteAsync(null);

        vm.OrdenSeleccionada = vm.Ordenes.Single(o => o.Id == 1);
        Assert.False(vm.IniciarCommand.CanExecute(null));

        vm.OrdenSeleccionada = vm.Ordenes.Single(o => o.Id == 2);
        Assert.True(vm.IniciarCommand.CanExecute(null));

        vm.OrdenSeleccionada = vm.Ordenes.Single(o => o.Id == 3);
        Assert.False(vm.IniciarCommand.CanExecute(null));
    }

    [Fact]
    public async Task Asignar_solo_se_habilita_con_orden_abierta_y_tecnico_elegido()
    {
        _catalogo.Tecnicos.Add(DatosVm.Tecnico(7));
        _ordenes.Ordenes.Add(DatosVm.Orden(1, EstadoOrden.Abierta));
        _ordenes.Ordenes.Add(DatosVm.Orden(2, EstadoOrden.Asignada));
        var vm = Crear();
        await vm.CargarCommand.ExecuteAsync(null);
        var tecnico = vm.Tecnicos.Single();

        vm.OrdenSeleccionada = vm.Ordenes.Single(o => o.Id == 1);
        Assert.False(vm.AsignarCommand.CanExecute(null));

        vm.TecnicoAsignar = tecnico;
        Assert.True(vm.AsignarCommand.CanExecute(null));

        vm.OrdenSeleccionada = vm.Ordenes.Single(o => o.Id == 2);
        vm.TecnicoAsignar = tecnico;
        Assert.False(vm.AsignarCommand.CanExecute(null));
    }

    [Fact]
    public async Task Asignar_envia_el_tecnico_y_actualiza_la_orden_seleccionada()
    {
        _catalogo.Tecnicos.Add(DatosVm.Tecnico(7));
        _ordenes.Ordenes.Add(DatosVm.Orden(1, EstadoOrden.Abierta));
        var vm = Crear();
        await vm.CargarCommand.ExecuteAsync(null);
        vm.OrdenSeleccionada = vm.Ordenes.Single();
        vm.TecnicoAsignar = vm.Tecnicos.Single();

        await vm.AsignarCommand.ExecuteAsync(null);

        Assert.Equal([(1, 7)], _ordenes.OrdenesAsignadas);
        Assert.Equal(EstadoOrden.Asignada, vm.OrdenSeleccionada?.Estado);
    }

    [Fact]
    public async Task Iniciar_envia_la_orden_seleccionada()
    {
        var vm = await ConOrdenSeleccionadaAsync(EstadoOrden.Asignada);

        await vm.IniciarCommand.ExecuteAsync(null);

        Assert.Equal([1], _ordenes.OrdenesIniciadas);
        Assert.Equal(EstadoOrden.EnProceso, vm.OrdenSeleccionada?.Estado);
    }

    [Fact]
    public async Task Cerrar_no_se_habilita_sin_horas_positivas()
    {
        var vm = await ConOrdenSeleccionadaAsync(EstadoOrden.EnProceso);

        Assert.False(vm.CerrarCommand.CanExecute(null));

        vm.HorasCierre = 0m;
        Assert.False(vm.CerrarCommand.CanExecute(null));

        vm.HorasCierre = 1m;
        Assert.True(vm.CerrarCommand.CanExecute(null));
    }

    [Fact]
    public async Task Cerrar_envia_horas_repuestos_y_temperatura_si_la_orden_registra_temperatura()
    {
        var vm = await ConOrdenSeleccionadaAsync(EstadoOrden.EnProceso, registraTemperatura: true);
        vm.HorasCierre = 2.5m;
        vm.TemperaturaCierre = -18m;
        vm.RepuestoAgregar = _catalogo.Repuestos[0];
        vm.CantidadAgregar = 2;
        vm.AgregarRepuestoCommand.Execute(null);

        await vm.CerrarCommand.ExecuteAsync(null);

        var cierre = Assert.Single(_ordenes.OrdenesCerradas);
        Assert.Equal(1, cierre.OrdenId);
        Assert.Equal(2.5m, cierre.HorasTrabajadas);
        Assert.Equal(-18m, cierre.Temperatura);
        Assert.Equal(new RepuestoCantidadDto(10, 2), Assert.Single(cierre.Repuestos));
    }

    [Fact]
    public async Task Cerrar_no_envia_temperatura_si_la_orden_no_la_registra()
    {
        var vm = await ConOrdenSeleccionadaAsync(EstadoOrden.EnProceso, registraTemperatura: false);
        vm.HorasCierre = 1m;
        vm.TemperaturaCierre = 20m;

        await vm.CerrarCommand.ExecuteAsync(null);

        var cierre = Assert.Single(_ordenes.OrdenesCerradas);
        Assert.Null(cierre.Temperatura);
    }

    [Fact]
    public async Task Agregar_el_mismo_repuesto_suma_las_cantidades()
    {
        var vm = await ConOrdenSeleccionadaAsync(EstadoOrden.EnProceso);
        var filtro = _catalogo.Repuestos[0];

        vm.RepuestoAgregar = filtro;
        vm.CantidadAgregar = 2;
        vm.AgregarRepuestoCommand.Execute(null);

        vm.RepuestoAgregar = filtro;
        vm.CantidadAgregar = 3;
        vm.AgregarRepuestoCommand.Execute(null);

        var linea = Assert.Single(vm.LineasRepuesto);
        Assert.Equal(filtro, linea.Repuesto);
        Assert.Equal(5, linea.Cantidad);
    }

    [Fact]
    public async Task Agregar_repuesto_no_se_habilita_sin_repuesto_elegido()
    {
        var vm = await ConOrdenSeleccionadaAsync(EstadoOrden.EnProceso);

        Assert.False(vm.AgregarRepuestoCommand.CanExecute(null));

        vm.RepuestoAgregar = _catalogo.Repuestos[1];
        Assert.True(vm.AgregarRepuestoCommand.CanExecute(null));
    }

    [Fact]
    public async Task Quitar_repuesto_elimina_la_linea_seleccionada()
    {
        var vm = await ConOrdenSeleccionadaAsync(EstadoOrden.EnProceso);
        vm.RepuestoAgregar = _catalogo.Repuestos[0];
        vm.AgregarRepuestoCommand.Execute(null);
        vm.RepuestoAgregar = _catalogo.Repuestos[1];
        vm.AgregarRepuestoCommand.Execute(null);

        vm.LineaSeleccionada = vm.LineasRepuesto[0];
        vm.QuitarRepuestoCommand.Execute(null);

        Assert.Equal(11, Assert.Single(vm.LineasRepuesto).Repuesto.Id);
    }

    [Fact]
    public async Task Cambiar_de_orden_descarta_los_datos_de_asignacion_y_cierre()
    {
        var vm = await ConOrdenSeleccionadaAsync(EstadoOrden.EnProceso);
        vm.HorasCierre = 3m;
        vm.RepuestoAgregar = _catalogo.Repuestos[0];
        vm.AgregarRepuestoCommand.Execute(null);

        vm.OrdenSeleccionada = vm.Ordenes.Single(o => o.Id == 2);

        Assert.Null(vm.HorasCierre);
        Assert.Empty(vm.LineasRepuesto);
    }

    [Fact]
    public async Task Regla_de_negocio_al_cerrar_se_muestra_en_MensajeError_y_no_deja_ocupado()
    {
        var vm = await ConOrdenSeleccionadaAsync(EstadoOrden.EnProceso);
        _ordenes.ErrorAlCerrar = new ReglaNegocioException("No hay stock suficiente de Filtro.");
        vm.HorasCierre = 1m;

        await vm.CerrarCommand.ExecuteAsync(null);

        Assert.Equal("No hay stock suficiente de Filtro.", vm.MensajeError);
        Assert.False(vm.EstaOcupado);
        Assert.Empty(_ordenes.OrdenesCerradas);
    }
}
