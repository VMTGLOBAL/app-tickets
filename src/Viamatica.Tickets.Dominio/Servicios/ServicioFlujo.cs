namespace Viamatica.Tickets.Dominio.Servicios;

public class ServicioFlujo(IConsultaProyectos consulta, IRepositorioProyectos repositorio)
{
    public async Task<FlujoDto> ObtenerAsync(string clave) =>
        Proyecciones.Flujo(await consulta.ProyectoAsync(clave));

    public Task<FlujoDto> AgregarEstadoAsync(string clave, AgregarEstadoSolicitud solicitud, Actor actor) =>
        ModificarAsync(clave, actor, p => p.AgregarEstado(solicitud.Nombre, solicitud.Categoria));

    public async Task<FlujoDto> ActualizarEstadoAsync(
        string clave, int estadoId, ActualizarEstadoSolicitud solicitud, Actor actor)
    {
        var tieneTickets = await TieneTicketsAsync(estadoId);
        return await ModificarAsync(clave, actor, p => p.ActualizarEstado(
            estadoId, solicitud.Nombre, solicitud.Categoria, solicitud.Orden, tieneTickets));
    }

    public async Task<FlujoDto> EliminarEstadoAsync(string clave, int estadoId, Actor actor)
    {
        var tieneTickets = await TieneTicketsAsync(estadoId);
        return await ModificarAsync(clave, actor, p => p.EliminarEstado(estadoId, tieneTickets));
    }

    public Task<FlujoDto> AgregarTransicionAsync(
        string clave, AgregarTransicionSolicitud solicitud, Actor actor) =>
        ModificarAsync(clave, actor, p => p.AgregarTransicion(solicitud.Nombre, solicitud.Origen, solicitud.Destino));

    public Task<FlujoDto> EliminarTransicionAsync(string clave, int transicionId, Actor actor) =>
        ModificarAsync(clave, actor, p => p.EliminarTransicion(transicionId));

    private async Task<FlujoDto> ModificarAsync(string clave, Actor actor, Action<Proyecto> cambio)
    {
        actor.ExigirAdministrador();
        var proyecto = await repositorio.ProyectoParaEditarAsync(clave);
        cambio(proyecto);
        await repositorio.GuardarAsync(proyecto);
        return Proyecciones.Flujo(proyecto);
    }

    private async Task<bool> TieneTicketsAsync(int estadoId) =>
        (await consulta.ContarTicketsPorEstadoAsync()).Any(c => c.EstadoId == estadoId && c.Total > 0);
}
