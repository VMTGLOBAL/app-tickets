namespace Viamatica.Tickets.Dominio.Servicios;

public class ServicioComentarios(
    IRepositorioTickets repositorio,
    IConsultaProyectos proyectos,
    IRepositorioUsuarios usuarios)
{
    public async Task<TicketDetalle> ComentarAsync(
        string clave, ComentarioSolicitud solicitud, int actorId, DateTime fecha)
    {
        var ticket = await repositorio.TicketParaEditarAsync(clave);
        var proyecto = await proyectos.ProyectoDeAsync(ticket);
        var autor = await usuarios.UsuarioAsync(actorId);

        ticket.Comentar(proyecto, solicitud.Texto, autor, fecha);
        await repositorio.GuardarAsync(ticket);
        return Proyecciones.Detalle(ticket, proyecto, await usuarios.PorIdAsync());
    }
}
