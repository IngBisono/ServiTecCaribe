using ServiTec.Dominio.Comun;
using ServiTec.Dominio.Equipos;
using ServiTec.Dominio.Equipos.Capacidades;

namespace ServiTec.Pruebas.Dominio;

public class EquipoTests
{
    [Fact]
    public void Aire_acondicionado_se_mantiene_cada_90_dias_desde_la_instalacion() =>
        Assert.Equal(Fabrica.Instalacion.AddDays(90), Fabrica.Aire().ProximoMantenimiento());

    [Fact]
    public void Caldera_se_mantiene_cada_180_dias() =>
        Assert.Equal(Fabrica.Instalacion.AddDays(180), Fabrica.Caldera().ProximoMantenimiento());

    [Fact]
    public void Camara_frigorifica_se_mantiene_cada_30_dias() =>
        Assert.Equal(Fabrica.Instalacion.AddDays(30), Fabrica.Camara().ProximoMantenimiento());

    [Fact]
    public void Ascensor_se_inspecciona_el_dia_1_del_mes_siguiente() =>
        Assert.Equal(new DateOnly(2025, 2, 1), Fabrica.Ascensor().ProximoMantenimiento());

    [Theory]
    [InlineData(5, 50)]    // 250 h / 5 h por día
    [InlineData(3, 84)]    // 83,3 se redondea hacia arriba
    [InlineData(0.5, 180)] // 500 días se recortan al tope
    public void Planta_electrica_se_mantiene_cada_250_horas_de_uso_con_tope(decimal horasDiarias, int diasEsperados) =>
        Assert.Equal(Fabrica.Instalacion.AddDays(diasEsperados), Fabrica.Planta(horasDiarias).ProximoMantenimiento());

    [Fact]
    public void El_proximo_mantenimiento_parte_del_ultimo_registrado()
    {
        var aire = Fabrica.Aire();
        var fecha = new DateOnly(2026, 6, 1);

        aire.RegistrarMantenimiento(fecha);

        Assert.Equal(fecha.AddDays(90), aire.ProximoMantenimiento());
    }

    [Fact]
    public void No_se_registra_un_mantenimiento_anterior_a_la_instalacion() =>
        Assert.Throws<ReglaNegocioException>(() => Fabrica.Aire().RegistrarMantenimiento(Fabrica.Instalacion.AddDays(-1)));

    [Fact]
    public void La_instalacion_no_puede_ser_futura() =>
        Assert.Throws<ReglaNegocioException>(() =>
            new Caldera(Fabrica.Hotel(), "CA-9", "Bosch", "Sótano", Fabrica.Hoy.AddDays(1), Fabrica.Hoy));

    [Fact]
    public void El_numero_de_serie_es_obligatorio() =>
        Assert.Throws<ReglaNegocioException>(() =>
            new Caldera(Fabrica.Hotel(), " ", "Bosch", "Sótano", Fabrica.Instalacion, Fabrica.Hoy));

    [Fact]
    public void Solo_los_equipos_pequenos_son_trasladables()
    {
        Assert.IsAssignableFrom<ITrasladable>(Fabrica.Aire());
        Assert.False(Fabrica.Ascensor() is ITrasladable);
        Assert.False(Fabrica.Planta() is ITrasladable);
    }

    [Fact]
    public void Un_equipo_trasladable_va_y_vuelve_del_taller()
    {
        var aire = Fabrica.Aire();

        aire.EnviarAlTaller();
        Assert.True(aire.EnTaller);
        Assert.Throws<ReglaNegocioException>(aire.EnviarAlTaller);

        aire.RetornarDelTaller();
        Assert.False(aire.EnTaller);
    }

    [Fact]
    public void La_camara_valida_su_rango_de_temperatura()
    {
        var camara = Fabrica.Camara();

        Assert.True(camara.EsTemperaturaAceptable(-20m));
        Assert.False(camara.EsTemperaturaAceptable(-10m));
        Assert.Throws<ReglaNegocioException>(() =>
            new CamaraFrigorifica(Fabrica.Hotel(), "CF-2", "Daikin", "Cocina", Fabrica.Instalacion, Fabrica.Hoy, -10m, -20m));
    }
}
