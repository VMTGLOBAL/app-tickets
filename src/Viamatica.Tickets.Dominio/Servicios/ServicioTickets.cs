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

    public async Task<TicketDetalle> CrearAsync(CrearTicketSolicitud solicitud, Actor actor, DateTime fecha)
    {
        for (var intento = 0; intento < IntentosDeNumero; intento++)
        {
            try
            {
                return await IntentarCrearAsync(solicitud, actor, fecha);
            }
            catch (ConflictoDeNumero)
            {
                // Otro tomó el número: se vuelve a leer el proyecto y se intenta con el siguiente.
            }
        }

        throw new ErrorDominio("Hay muchos tickets creándose a la vez en este proyecto. Vuelve a intentarlo.");
    }

    private async Task<TicketDetalle> IntentarCrearAsync(
        CrearTicketSolicitud solicitud, Actor actor, DateTime fecha)
    {
        var proyecto = await repositorioProyectos.ProyectoParaEditarAsync(solicitud.Proyecto ?? "");
        var informante = await usuarios.UsuarioAsync(actor.UsuarioId);
        var responsable = await ResponsableAsync(solicitud.Responsable, actor);
        var orden = await repositorio.SiguienteOrdenAsync(proyecto.EstadoInicial().Id);
        var ticket = Ticket.Crear(proyecto, solicitud, informante, orden, fecha, responsable);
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
        string clave, EditarTicketSolicitud solicitud, Actor actor, DateTime fecha)
    {
        var ticket = await repositorio.TicketParaEditarAsync(clave);
        var proyecto = await proyectos.ProyectoDeAsync(ticket);
        Aplicar(ticket, proyecto, solicitud, actor, fecha);
        await repositorio.GuardarAsync(ticket);
        return await DetalleAsync(ticket, proyecto);
    }

    public async Task<TicketDetalle> AsignarAsync(
        string clave, AsignarSolicitud solicitud, Actor actor, DateTime fecha)
    {
        var ticket = await repositorio.TicketParaEditarAsync(clave);
        var proyecto = await proyectos.ProyectoDeAsync(ticket);
        var nuevo = await ResponsableAsync(solicitud.Responsable, actor);
        var anterior = ticket.ResponsableId is { } id ? await usuarios.UsuarioAsync(id) : null;

        ticket.Asignar(proyecto, nuevo, anterior, actor, fecha);
        await repositorio.GuardarAsync(ticket);
        return await DetalleAsync(ticket, proyecto);
    }

    /// <summary>Regla R27: lo asignado a quien consulta y sin resolver; lo urgente y antiguo primero.</summary>
    public async Task<IReadOnlyList<TicketResumen>> MisTicketsAsync(Actor actor)
    {
        var porId = (await proyectos.ListarAsync()).ToDictionary(p => p.Id);
        var abiertos = porId.Values.SelectMany(p => p.Estados)
            .Where(e => e.Categoria != CategoriaEstado.Hecho)
            .Select(e => e.Id)
            .ToList();
        var tickets = await consulta.ListarAsync(
            new CriteriosTickets { ResponsableId = actor.UsuarioId, EstadoIds = abiertos });
        var personas = await usuarios.PorIdAsync();

        return [.. tickets
            .OrderByDescending(t => t.Prioridad)
            .ThenBy(t => t.CreadoEl)
            .ThenBy(t => t.Id)
            .Select(t => Proyecciones.Resumen(t, porId[t.ProyectoId], personas))];
    }

    public async Task<PaginaTickets> ConsultarAsync(FiltroTickets filtro, Actor actor)
    {
        filtro = filtro with { Responsable = actor.AliasDe(filtro.Responsable) };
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
        Ticket ticket, Proyecto proyecto, EditarTicketSolicitud cambios, Actor actor, DateTime fecha)
    {
        if (cambios.Titulo is not null) ticket.CambiarTitulo(proyecto, cambios.Titulo, actor, fecha);
        if (cambios.Descripcion is not null) ticket.CambiarDescripcion(proyecto, cambios.Descripcion, actor, fecha);
        if (cambios.Tipo is { } tipo) ticket.CambiarTipo(proyecto, tipo, actor, fecha);
        if (cambios.Prioridad is { } prioridad) ticket.CambiarPrioridad(proyecto, prioridad, actor, fecha);
        if (cambios.Etiquetas is not null) ticket.CambiarEtiquetas(proyecto, cambios.Etiquetas, actor, fecha);
    }

    private async Task<Usuario?> ResponsableAsync(string? responsable, Actor actor) =>
        string.IsNullOrWhiteSpace(responsable)
            ? null
            : await usuarios.UsuarioAsync(actor.AliasDe(responsable)!);

    private async Task<TicketDetalle> DetalleAsync(Ticket ticket, Proyecto proyecto) =>
        Proyecciones.Detalle(ticket, proyecto, await usuarios.PorIdAsync());
}
