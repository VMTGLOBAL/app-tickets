namespace Viamatica.Tickets.Dominio.Servicios;

public class ServicioFlujo(IConsultaProyectos consulta, IRepositorioProyectos repositorio)
{
    public async Task<FlujoDto> ObtenerAsync(string clave) =>
        Proyecciones.Flujo(await consulta.ProyectoAsync(clave));

    public Task<FlujoDto> AgregarEstadoAsync(string clave, AgregarEstadoSolicitud solicitud) =>
        ModificarAsync(clave, p => p.AgregarEstado(solicitud.Nombre, solicitud.Categoria));

    public async Task<FlujoDto> ActualizarEstadoAsync(string clave, int estadoId, ActualizarEstadoSolicitud solicitud)
    {
        var tieneTickets = await TieneTicketsAsync(estadoId);
        return await ModificarAsync(clave, p => p.ActualizarEstado(
            estadoId, solicitud.Nombre, solicitud.Categoria, solicitud.Orden, tieneTickets));
    }

    public async Task<FlujoDto> EliminarEstadoAsync(string clave, int estadoId)
    {
        var tieneTickets = await TieneTicketsAsync(estadoId);
        return await ModificarAsync(clave, p => p.EliminarEstado(estadoId, tieneTickets));
    }

    public Task<FlujoDto> AgregarTransicionAsync(string clave, AgregarTransicionSolicitud solicitud) =>
        ModificarAsync(clave, p => p.AgregarTransicion(solicitud.Nombre, solicitud.Origen, solicitud.Destino));

    public Task<FlujoDto> EliminarTransicionAsync(string clave, int transicionId) =>
        ModificarAsync(clave, p => p.EliminarTransicion(transicionId));

    private async Task<FlujoDto> ModificarAsync(string clave, Action<Proyecto> cambio)
    {
        var proyecto = await repositorio.ProyectoParaEditarAsync(clave);
        cambio(proyecto);
        await repositorio.GuardarAsync(proyecto);
        return Proyecciones.Flujo(proyecto);
    }

    private async Task<bool> TieneTicketsAsync(int estadoId) =>
        (await consulta.ContarTicketsPorEstadoAsync()).Any(c => c.EstadoId == estadoId && c.Total > 0);
}
