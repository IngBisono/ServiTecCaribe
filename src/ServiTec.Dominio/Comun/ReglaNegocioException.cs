namespace ServiTec.Dominio.Comun;

/// <summary>
/// Violación de una regla del negocio. Las capas superiores la muestran al usuario tal cual,
/// por eso el mensaje se redacta para la coordinadora, no para el programador.
/// </summary>
public sealed class ReglaNegocioException(string mensaje) : Exception(mensaje);
