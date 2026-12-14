using ServiTec.Dominio.Equipos;
using ServiTec.Dominio.Hoteles;
using ServiTec.Dominio.Ordenes;
using ServiTec.Dominio.Prioridades;

namespace ServiTec.Pruebas.Dominio;

public class CalculadoraPrioridadTests
{
    private readonly CalculadoraPrioridad _calculadora = new(ReglasPrioridadIniciales.Crear());

    [Theory]
    [InlineData(TipoContrato.Basico, Prioridad.Baja)]
    [InlineData(TipoContrato.Premium, Prioridad.Alta)]
    [InlineData(TipoContrato.GarantiaFabrica, Prioridad.Media)]
    public void Un_aire_acondicionado_toma_la_prioridad_del_contrato(TipoContrato contrato, Prioridad esperada) =>
        Assert.Equal(esperada, _calculadora.Calcular(Fabrica.Aire(), contrato));

    [Fact]
    public void Gana_la_regla_mas_alta_ascensor_en_hotel_basico_es_alta() =>
        Assert.Equal(Prioridad.Alta, _calculadora.Calcular(Fabrica.Ascensor(), TipoContrato.Basico));

    [Fact]
    public void Sin_reglas_aplicables_la_prioridad_es_media() =>
        Assert.Equal(Prioridad.Media, new CalculadoraPrioridad([]).Calcular(Fabrica.Caldera(), TipoContrato.Premium));

    /// <summary>
    /// Evento de cambio 2: la regla nueva es una clase nueva que se agrega a la lista.
    /// Ni la calculadora ni las reglas existentes cambian.
    /// </summary>
    [Fact]
    public void Evento_2_premium_con_caldera_es_critica_agregando_solo_una_regla()
    {
        var calculadora = new CalculadoraPrioridad([.. ReglasPrioridadIniciales.Crear(), new ReglaPremiumConCaldera()]);

        Assert.Equal(Prioridad.Critica, calculadora.Calcular(Fabrica.Caldera(), TipoContrato.Premium));
        Assert.Equal(Prioridad.Alta, calculadora.Calcular(Fabrica.Aire(), TipoContrato.Premium));
    }

    private sealed class ReglaPremiumConCaldera : IReglaPrioridad
    {
        public Prioridad? Evaluar(Equipo equipo, TipoContrato contrato) =>
            equipo is Caldera && contrato == TipoContrato.Premium ? Prioridad.Critica : null;
    }
}
