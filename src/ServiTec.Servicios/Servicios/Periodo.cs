using ServiTec.Dominio.Comun;

namespace ServiTec.Servicios.Servicios;

internal static class Periodo
{
    /// <summary>Mes calendario como intervalo semiabierto [primer día del mes, primer día del mes siguiente).</summary>
    public static (DateTime Desde, DateTime Hasta) DeMes(int anio, int mes)
    {
        if (anio is < 1 or > 9998 || mes is < 1 or > 12)
            throw new ReglaNegocioException("El período debe tener un año válido y un mes entre 1 y 12.");
        var desde = new DateTime(anio, mes, 1);
        return (desde, desde.AddMonths(1));
    }
}
