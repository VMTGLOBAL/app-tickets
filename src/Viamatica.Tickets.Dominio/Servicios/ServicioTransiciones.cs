namespace Viamatica.Tickets.Dominio.Servicios;

public class ServicioTransiciones(
    IConsultaTickets consulta,
    IRepositorioTickets repositorio,
    IConsultaProyectos proyectos,
    IRepositorioUsuarios usuarios)
{
    public async Task<IReadOnlyList<TransicionDisponible>> ListarDisponiblesAsync(string clave)
    {
        var ticket = await consulta.TicketAsync(clave, conDetalle: false);
        return Proyecciones.Disponibles(ticket, await proyectos.ProyectoDeAsync(ticket));
    }

    public async Task<TicketDetalle> EjecutarAsync(
        string clave, TransicionSolicitud solicitud, int actorId, DateTime fecha)
    {
        var ticket = await repositorio.TicketParaEditarAsync(clave);
        var proyecto = await proyectos.ProyectoDeAsync(ticket);
        var destino = proyecto.EstadoPorNombre(solicitud.EstadoDestino);
        var orden = await repositorio.SiguienteOrdenAsync(destino.Id);

        ticket.CambiarEstado(proyecto, solicitud, orden, actorId, fecha);
        await repositorio.GuardarAsync(ticket);
        return Proyecciones.Detalle(ticket, proyecto, await usuarios.PorIdAsync());
    }
}
