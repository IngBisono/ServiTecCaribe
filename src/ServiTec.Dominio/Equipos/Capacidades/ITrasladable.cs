namespace ServiTec.Dominio.Equipos.Capacidades;

/// <summary>Equipo pequeño que puede llevarse al taller. Ascensores y plantas eléctricas no la implementan.</summary>
public interface ITrasladable
{
    bool EnTaller { get; }
    void EnviarAlTaller();
    void RetornarDelTaller();
}
