namespace ServiTec.Dominio.Equipos.Capacidades;

/// <summary>
/// Marcador: solo un técnico con certificación vigente puede atender este equipo.
/// Es una interfaz sin miembros porque la regla vive en <see cref="Ordenes.OrdenTrabajo.Asignar"/>;
/// el equipo solo declara que la necesita.
/// </summary>
public interface IRequiereCertificacion;
