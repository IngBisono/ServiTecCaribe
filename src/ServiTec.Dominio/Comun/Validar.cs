namespace ServiTec.Dominio.Comun;

/// <summary>Guardas reutilizadas por las entidades para validar su propio estado.</summary>
internal static class Validar
{
    public static string TextoObligatorio(string? valor, string campo)
    {
        if (string.IsNullOrWhiteSpace(valor))
            throw new ReglaNegocioException($"{campo} es obligatorio.");
        return valor.Trim();
    }

    public static void Que(bool condicion, string mensaje)
    {
        if (!condicion)
            throw new ReglaNegocioException(mensaje);
    }
}
