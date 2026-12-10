namespace Viamatica.Tickets.Dominio.Servicios;

public class ServicioComentarios(
    IRepositorioTickets repositorio,
    IConsultaProyectos proyectos,
    IRepositorioUsuarios usuarios)
{
    private const int IntentosDeGuardado = 10;

    public async Task<TicketDetalle> ComentarAsync(
        string clave, ComentarioSolicitud solicitud, int actorId, DateTime fecha)
    {
        // Un comentario solo añade: si el ticket cambió entretanto, se vuelve a leer y se guarda.
        for (var intento = 1; ; intento++)
        {
            try
            {
                return await IntentarComentarAsync(clave, solicitud, actorId, fecha);
            }
            catch (ConflictoDeEdicion) when (intento < IntentosDeGuardado)
            {
            }
        }
    }

    private async Task<TicketDetalle> IntentarComentarAsync(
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
