using ServiTec.Dominio.Comun;
using ServiTec.Presentacion.ViewModels;

namespace ServiTec.Pruebas.Presentacion;

public class EquiposPorHotelViewModelTests
{
    private readonly EquipoServiceFalso _equipos = new();

    private EquiposPorHotelViewModel Crear() => new(_equipos);

    private void SembrarDosHoteles()
    {
        _equipos.Hoteles.Add(DatosVm.Hotel(1, "Hotel Uno"));
        _equipos.Hoteles.Add(DatosVm.Hotel(2, "Hotel Dos"));
        _equipos.Equipos.Add(DatosVm.Equipo(10, 1));
        _equipos.Equipos.Add(DatosVm.Equipo(11, 1));
        _equipos.Equipos.Add(DatosVm.Equipo(20, 2));
    }

    [Fact]
    public async Task Cargar_selecciona_el_primer_hotel_y_carga_sus_equipos()
    {
        SembrarDosHoteles();
        var vm = Crear();

        await vm.CargarCommand.ExecuteAsync(null);

        Assert.Equal(2, vm.Hoteles.Count);
        Assert.Equal(1, vm.HotelSeleccionado?.Id);
        Assert.Equal([10, 11], vm.Equipos.Select(e => e.Id));
    }

    [Fact]
    public async Task Seleccionar_otro_hotel_carga_sus_equipos_y_limpia_la_seleccion()
    {
        SembrarDosHoteles();
        var vm = Crear();
        await vm.CargarCommand.ExecuteAsync(null);
        vm.EquipoSeleccionado = vm.Equipos[0];

        vm.HotelSeleccionado = vm.Hoteles.Single(h => h.Id == 2);

        Assert.Equal([20], vm.Equipos.Select(e => e.Id));
        Assert.Null(vm.EquipoSeleccionado);
    }

    [Fact]
    public async Task Cargar_conserva_el_hotel_seleccionado_si_sigue_existiendo()
    {
        SembrarDosHoteles();
        var vm = Crear();
        await vm.CargarCommand.ExecuteAsync(null);
        vm.HotelSeleccionado = vm.Hoteles.Single(h => h.Id == 2);

        await vm.CargarCommand.ExecuteAsync(null);

        Assert.Equal(2, vm.HotelSeleccionado?.Id);
    }

    [Fact]
    public async Task Los_comandos_de_taller_solo_se_habilitan_para_equipos_trasladables_segun_en_taller()
    {
        _equipos.Hoteles.Add(DatosVm.Hotel(1));
        _equipos.Equipos.Add(DatosVm.Equipo(1, 1, trasladable: true, enTaller: false));
        _equipos.Equipos.Add(DatosVm.Equipo(2, 1, trasladable: true, enTaller: true));
        _equipos.Equipos.Add(DatosVm.Equipo(3, 1, trasladable: false, enTaller: false));
        var vm = Crear();
        await vm.CargarCommand.ExecuteAsync(null);

        vm.EquipoSeleccionado = vm.Equipos.Single(e => e.Id == 1);
        Assert.True(vm.EnviarAlTallerCommand.CanExecute(null));
        Assert.False(vm.RetornarDelTallerCommand.CanExecute(null));

        vm.EquipoSeleccionado = vm.Equipos.Single(e => e.Id == 2);
        Assert.False(vm.EnviarAlTallerCommand.CanExecute(null));
        Assert.True(vm.RetornarDelTallerCommand.CanExecute(null));

        vm.EquipoSeleccionado = vm.Equipos.Single(e => e.Id == 3);
        Assert.False(vm.EnviarAlTallerCommand.CanExecute(null));
        Assert.False(vm.RetornarDelTallerCommand.CanExecute(null));
    }

    [Fact]
    public async Task Enviar_al_taller_actualiza_el_equipo_y_cambia_los_comandos_habilitados()
    {
        _equipos.Hoteles.Add(DatosVm.Hotel(1));
        _equipos.Equipos.Add(DatosVm.Equipo(1, 1, trasladable: true));
        var vm = Crear();
        await vm.CargarCommand.ExecuteAsync(null);
        vm.EquipoSeleccionado = vm.Equipos.Single();

        await vm.EnviarAlTallerCommand.ExecuteAsync(null);

        Assert.Equal([1], _equipos.EquiposEnviadosAlTaller);
        Assert.True(vm.Equipos.Single().EnTaller);
        Assert.True(vm.EquipoSeleccionado?.EnTaller);
        Assert.False(vm.EnviarAlTallerCommand.CanExecute(null));
        Assert.True(vm.RetornarDelTallerCommand.CanExecute(null));
    }

    [Fact]
    public async Task Retornar_del_taller_actualiza_el_equipo_y_cambia_los_comandos_habilitados()
    {
        _equipos.Hoteles.Add(DatosVm.Hotel(1));
        _equipos.Equipos.Add(DatosVm.Equipo(1, 1, trasladable: true, enTaller: true));
        var vm = Crear();
        await vm.CargarCommand.ExecuteAsync(null);
        vm.EquipoSeleccionado = vm.Equipos.Single();

        await vm.RetornarDelTallerCommand.ExecuteAsync(null);

        Assert.Equal([1], _equipos.EquiposRetornados);
        Assert.False(vm.EquipoSeleccionado?.EnTaller);
        Assert.True(vm.EnviarAlTallerCommand.CanExecute(null));
        Assert.False(vm.RetornarDelTallerCommand.CanExecute(null));
    }

    [Fact]
    public async Task Regla_de_negocio_del_taller_se_muestra_en_MensajeError_y_no_deja_ocupado()
    {
        _equipos.Hoteles.Add(DatosVm.Hotel(1));
        _equipos.Equipos.Add(DatosVm.Equipo(1, 1, trasladable: true));
        _equipos.ErrorAlEnviarAlTaller = new ReglaNegocioException("El equipo ya está en el taller.");
        var vm = Crear();
        await vm.CargarCommand.ExecuteAsync(null);
        vm.EquipoSeleccionado = vm.Equipos.Single();

        await vm.EnviarAlTallerCommand.ExecuteAsync(null);

        Assert.Equal("El equipo ya está en el taller.", vm.MensajeError);
        Assert.False(vm.EstaOcupado);
        Assert.Empty(_equipos.EquiposEnviadosAlTaller);
    }

    [Fact]
    public async Task Cargar_de_nuevo_con_el_mismo_hotel_refresca_sus_equipos()
    {
        _equipos.Hoteles.Add(DatosVm.Hotel(1));
        _equipos.Equipos.Add(DatosVm.Equipo(1, 1));
        var vm = Crear();
        await vm.CargarCommand.ExecuteAsync(null);
        _equipos.Equipos.Add(DatosVm.Equipo(2, 1));

        await vm.CargarCommand.ExecuteAsync(null);

        Assert.Equal([1, 2], vm.Equipos.Select(e => e.Id));
    }
}
