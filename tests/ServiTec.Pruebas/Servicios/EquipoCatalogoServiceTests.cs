using ServiTec.Dominio.Comun;
using ServiTec.Dominio.Equipos;
using ServiTec.Dominio.Hoteles;
using ServiTec.Dominio.Tecnicos;
using ServiTec.Servicios.Contratos;

namespace ServiTec.Pruebas.Servicios;

public class EquipoCatalogoServiceTests : IAsyncLifetime
{
    private static readonly DateOnly Hoy = new(2026, 12, 13);

    private EntornoServicios _entorno = null!;
    private Hotel _hotel = null!;
    private AireAcondicionado _aire = null!;
    private Ascensor _ascensor = null!;

    public async Task InitializeAsync()
    {
        _entorno = await EntornoServicios.CrearConEsquemaAsync();
        _hotel = new Hotel("Hotel Uno", "uno@hotel.example", TipoContrato.GarantiaFabrica);
        var instalacion = new DateOnly(2026, 1, 20);
        _aire = new AireAcondicionado(_hotel, "AC-1", "Carrier", "Lobby", instalacion, Hoy);
        _ascensor = new Ascensor(_hotel, "AS-1", "Otis", "Torre A", instalacion, Hoy);
        await _entorno.GuardarAsync(c => c.AddRange(
            _aire, _ascensor,
            new Tecnico("Ana", Hoy.AddDays(1)), new Tecnico("Luis", Hoy.AddDays(-1)), new Tecnico("Sin certificación")));
    }

    public async Task DisposeAsync() => await _entorno.DisposeAsync();

    [Fact]
    public async Task Listar_por_hotel_incluye_capacidades_y_proximo_mantenimiento()
    {
        var equipos = await _entorno.Obtener<IEquipoService>().ListarPorHotelAsync(_hotel.Id);

        var aire = equipos.Single(e => e.NumeroSerie == "AC-1");
        Assert.Equal("Aire acondicionado", aire.Tipo);
        Assert.True(aire.EsTrasladable);
        Assert.False(aire.EnTaller);
        Assert.Equal(new DateOnly(2026, 4, 20), aire.ProximoMantenimiento);
        var ascensor = equipos.Single(e => e.NumeroSerie == "AS-1");
        Assert.False(ascensor.EsTrasladable);
        Assert.True(ascensor.RequiereCertificacion);
        Assert.Equal(new DateOnly(2026, 2, 1), ascensor.ProximoMantenimiento);
    }

    [Fact]
    public async Task Enviar_y_retornar_del_taller_persiste_el_estado()
    {
        var servicio = _entorno.Obtener<IEquipoService>();

        await servicio.EnviarAlTallerAsync(_aire.Id);
        Assert.True((await servicio.ListarPorHotelAsync(_hotel.Id)).Single(e => e.Id == _aire.Id).EnTaller);

        await Assert.ThrowsAsync<ReglaNegocioException>(() => servicio.EnviarAlTallerAsync(_aire.Id));

        await servicio.RetornarDelTallerAsync(_aire.Id);
        Assert.False((await servicio.ListarPorHotelAsync(_hotel.Id)).Single(e => e.Id == _aire.Id).EnTaller);
    }

    [Fact]
    public async Task Enviar_al_taller_un_equipo_no_trasladable_o_inexistente_es_un_error_de_negocio()
    {
        var servicio = _entorno.Obtener<IEquipoService>();

        var error = await Assert.ThrowsAsync<ReglaNegocioException>(() => servicio.EnviarAlTallerAsync(_ascensor.Id));
        Assert.Contains("no se puede trasladar", error.Message);
        await Assert.ThrowsAsync<ReglaNegocioException>(() => servicio.EnviarAlTallerAsync(9999));
        await Assert.ThrowsAsync<ReglaNegocioException>(() => servicio.RetornarDelTallerAsync(9999));
    }

    [Fact]
    public async Task Catalogos_listan_hoteles_y_tecnicos_con_certificacion_vigente_segun_el_reloj()
    {
        var hoteles = await _entorno.Obtener<IEquipoService>().ListarHotelesAsync();
        Assert.Equal(new HotelDto(_hotel.Id, "Hotel Uno", TipoContrato.GarantiaFabrica), Assert.Single(hoteles));

        var tecnicos = await _entorno.Obtener<ICatalogoService>().ListarTecnicosAsync();
        Assert.Equal(
            [("Ana", true), ("Luis", false), ("Sin certificación", false)],
            tecnicos.Select(t => (t.Nombre, t.CertificacionVigente)));
    }
}
