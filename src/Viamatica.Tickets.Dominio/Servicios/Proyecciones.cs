namespace Viamatica.Tickets.Dominio.Servicios;

/// <summary>Convierte las entidades en los registros que entrega la API.</summary>
internal static class Proyecciones
{
    public static PersonaDto Persona(IReadOnlyDictionary<int, Usuario> usuarios, int id)
    {
        var usuario = usuarios[id];
        return new PersonaDto(usuario.Alias, usuario.Nombre);
    }

    public static FlujoDto Flujo(Proyecto proyecto)
    {
        var estados = proyecto.Estados.OrderBy(e => e.Orden)
            .Select(e => new EstadoDto(e.Id, e.Nombre, e.Categoria, e.Orden, e.EsInicial));
        var transiciones = proyecto.Transiciones.OrderBy(t => t.Id)
            .Select(t => new TransicionDto(
                t.Id,
                t.Nombre,
                proyecto.EstadoPorId(t.EstadoOrigenId).Nombre,
                proyecto.EstadoPorId(t.EstadoDestinoId).Nombre));

        return new FlujoDto([.. estados], [.. transiciones]);
    }

    public static IReadOnlyList<TransicionDisponible> Disponibles(Ticket ticket, Proyecto proyecto)
    {
        if (proyecto.Archivado) return [];
        var origen = proyecto.EstadoPorId(ticket.EstadoId);

        return [.. proyecto.Transiciones
            .Where(t => t.SaleDe(origen))
            .Select(t => (t.Nombre, Destino: proyecto.EstadoPorId(t.EstadoDestinoId)))
            .OrderBy(t => t.Destino.Orden)
            .Select(t => new TransicionDisponible(
                t.Nombre,
                t.Destino.Nombre,
                t.Destino.Categoria,
                origen.ExigeResolucionHacia(t.Destino),
                origen.ExigeMotivoHacia(t.Destino)))];
    }

    public static TicketResumen Resumen(Ticket ticket, Proyecto proyecto, IReadOnlyDictionary<int, Usuario> usuarios)
    {
        var estado = proyecto.EstadoPorId(ticket.EstadoId);
        return new TicketResumen(
            ticket.Clave,
            ticket.Tipo,
            ticket.Titulo,
            ticket.Prioridad,
            estado.Nombre,
            estado.Categoria,
            ticket.ResponsableId is { } id ? Persona(usuarios, id) : null,
            Etiquetas(ticket),
            ticket.Orden,
            ticket.ActualizadoEl);
    }

    public static TicketDetalle Detalle(Ticket ticket, Proyecto proyecto, IReadOnlyDictionary<int, Usuario> usuarios)
    {
        var resumen = Resumen(ticket, proyecto, usuarios);
        var comentarios = ticket.Comentarios.OrderBy(c => c.Fecha).ThenBy(c => c.Id)
            .Select(c => new ComentarioDto(Persona(usuarios, c.AutorId), c.Via, c.Texto, c.Fecha));

        return new TicketDetalle(
            resumen.Clave, resumen.Tipo, resumen.Titulo, resumen.Prioridad, resumen.Estado, resumen.Categoria,
            resumen.Responsable, resumen.Etiquetas, resumen.Orden, resumen.ActualizadoEl,
            proyecto.Clave,
            ticket.Descripcion,
            Persona(usuarios, ticket.InformanteId),
            ticket.CreadoEl,
            ticket.ResueltoEl,
            ticket.Resolucion,
            ticket.CommitSolucion,
            [.. comentarios],
            Historial(ticket, usuarios),
            Disponibles(ticket, proyecto));
    }

    /// <summary>Del cambio más reciente al más antiguo.</summary>
    public static IReadOnlyList<CambioDto> Historial(Ticket ticket, IReadOnlyDictionary<int, Usuario> usuarios) =>
        [.. ticket.Historial
            .OrderByDescending(c => c.Fecha)
            .ThenByDescending(c => c.Id)
            .Select(c => new CambioDto(
                Persona(usuarios, c.AutorId), c.Via, c.Fecha, c.Campo, c.ValorAnterior, c.ValorNuevo))];

    private static IReadOnlyList<string> Etiquetas(Ticket ticket) =>
        [.. ticket.Etiquetas.Select(e => e.Nombre).Order()];
}
