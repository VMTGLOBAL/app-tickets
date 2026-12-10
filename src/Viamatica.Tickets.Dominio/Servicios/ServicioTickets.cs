namespace Viamatica.Tickets.Dominio.Servicios;

public class ServicioTickets(
    IConsultaTickets consulta,
    IRepositorioTickets repositorio,
    IConsultaProyectos proyectos,
    IRepositorioProyectos repositorioProyectos,
    IRepositorioUsuarios usuarios)
{
    private const int TamanoPorDefecto = 20;
    private const int TamanoMaximo = 100;
    private const int IntentosDeNumero = 10;

    public async Task<TicketDetalle> CrearAsync(CrearTicketSolicitud solicitud, int actorId, DateTime fecha)
    {
        for (var intento = 0; intento < IntentosDeNumero; intento++)
        {
            try
            {
                return await IntentarCrearAsync(solicitud, actorId, fecha);
            }
            catch (ConflictoDeNumero)
            {
                // Otro tomó el número: se vuelve a leer el proyecto y se intenta con el siguiente.
            }
        }

        throw new ErrorDominio("Hay muchos tickets creándose a la vez en este proyecto. Vuelve a intentarlo.");
    }

    private async Task<TicketDetalle> IntentarCrearAsync(
        CrearTicketSolicitud solicitud, int actorId, DateTime fecha)
    {
        var proyecto = await repositorioProyectos.ProyectoParaEditarAsync(solicitud.Proyecto ?? "");
        var informante = await usuarios.UsuarioAsync(actorId);
        var orden = await repositorio.SiguienteOrdenAsync(proyecto.EstadoInicial().Id);
        var ticket = Ticket.Crear(proyecto, solicitud, informante, orden, fecha);
        await repositorio.AgregarAsync(proyecto, ticket);
        return await DetalleAsync(ticket, proyecto);
    }

    public async Task<TicketDetalle> ObtenerAsync(string clave)
    {
        var ticket = await consulta.TicketAsync(clave, conDetalle: true);
        return await DetalleAsync(ticket, await proyectos.ProyectoDeAsync(ticket));
    }

    public async Task<IReadOnlyList<CambioDto>> HistorialAsync(string clave)
    {
        var ticket = await consulta.TicketAsync(clave, conDetalle: true);
        return Proyecciones.Historial(ticket, await usuarios.PorIdAsync());
    }

    public async Task<TicketDetalle> EditarAsync(
        string clave, EditarTicketSolicitud solicitud, int actorId, DateTime fecha)
    {
        var ticket = await repositorio.TicketParaEditarAsync(clave);
        var proyecto = await proyectos.ProyectoDeAsync(ticket);
        Aplicar(ticket, proyecto, solicitud, actorId, fecha);
        await repositorio.GuardarAsync(ticket);
        return await DetalleAsync(ticket, proyecto);
    }

    public async Task<TicketDetalle> AsignarAsync(
        string clave, AsignarSolicitud solicitud, int actorId, DateTime fecha)
    {
        var ticket = await repositorio.TicketParaEditarAsync(clave);
        var proyecto = await proyectos.ProyectoDeAsync(ticket);
        var nuevo = string.IsNullOrWhiteSpace(solicitud.Responsable)
            ? null
            : await usuarios.UsuarioAsync(solicitud.Responsable);
        var anterior = ticket.ResponsableId is { } id ? await usuarios.UsuarioAsync(id) : null;

        ticket.Asignar(proyecto, nuevo, anterior, actorId, fecha);
        await repositorio.GuardarAsync(ticket);
        return await DetalleAsync(ticket, proyecto);
    }

    public async Task<PaginaTickets> ConsultarAsync(FiltroTickets filtro)
    {
        IReadOnlyList<Proyecto> incluidos = string.IsNullOrWhiteSpace(filtro.Proyecto)
            ? await proyectos.ListarAsync()
            : [await proyectos.ProyectoAsync(filtro.Proyecto)];
        var criterios = (await Criterios.DesdeAsync(filtro, usuarios)) with
        {
            ProyectoId = string.IsNullOrWhiteSpace(filtro.Proyecto) ? null : incluidos[0].Id,
            EstadoIds = EstadosFiltrados(filtro, incluidos),
            Pagina = Math.Max(filtro.Pagina ?? 1, 1),
            Tamano = filtro.Tamano is > 0 ? Math.Min(filtro.Tamano.Value, TamanoMaximo) : TamanoPorDefecto,
        };

        var resultado = await consulta.ConsultarAsync(criterios);
        var porId = incluidos.ToDictionary(p => p.Id);
        var personas = await usuarios.PorIdAsync();
        var elementos = resultado.Elementos.Select(t => Proyecciones.Resumen(t, porId[t.ProyectoId], personas));
        return new PaginaTickets([.. elementos], criterios.Pagina, criterios.Tamano, resultado.Total);
    }

    private static IReadOnlyCollection<int>? EstadosFiltrados(FiltroTickets filtro, IReadOnlyList<Proyecto> incluidos)
    {
        if (string.IsNullOrWhiteSpace(filtro.Estado) && filtro.Categoria is null) return null;

        var estados = incluidos.SelectMany(p => p.Estados).ToList();
        if (!string.IsNullOrWhiteSpace(filtro.Estado))
        {
            estados = estados
                .Where(e => string.Equals(e.Nombre, filtro.Estado.Trim(), StringComparison.OrdinalIgnoreCase))
                .ToList();
            if (estados.Count == 0) throw new NoEncontrado($"No existe el estado «{filtro.Estado}».");
        }

        return [.. estados.Where(e => filtro.Categoria is null || e.Categoria == filtro.Categoria).Select(e => e.Id)];
    }

    private static void Aplicar(
        Ticket ticket, Proyecto proyecto, EditarTicketSolicitud cambios, int actorId, DateTime fecha)
    {
        if (cambios.Titulo is not null) ticket.CambiarTitulo(proyecto, cambios.Titulo, actorId, fecha);
        if (cambios.Descripcion is not null) ticket.CambiarDescripcion(proyecto, cambios.Descripcion, actorId, fecha);
        if (cambios.Tipo is { } tipo) ticket.CambiarTipo(proyecto, tipo, actorId, fecha);
        if (cambios.Prioridad is { } prioridad) ticket.CambiarPrioridad(proyecto, prioridad, actorId, fecha);
        if (cambios.Etiquetas is not null) ticket.CambiarEtiquetas(proyecto, cambios.Etiquetas, actorId, fecha);
    }

    private async Task<TicketDetalle> DetalleAsync(Ticket ticket, Proyecto proyecto) =>
        Proyecciones.Detalle(ticket, proyecto, await usuarios.PorIdAsync());
}
