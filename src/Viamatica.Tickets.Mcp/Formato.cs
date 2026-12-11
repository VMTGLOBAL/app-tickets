using System.Globalization;
using System.Text;
using Viamatica.Tickets.Dominio;

namespace Viamatica.Tickets.Mcp;

/// <summary>Convierte las respuestas de la API en Markdown corto, pensado para un modelo.</summary>
public static class Formato
{
    private const int ComentariosVisibles = 5;

    public static string Lista(IReadOnlyList<TicketResumen> tickets, string avisoSiVacia) =>
        tickets.Count == 0
            ? avisoSiVacia
            : string.Join('\n', tickets.Select(t =>
                $"- {t.Clave} · {t.Prioridad} · {t.Tipo} · {t.Estado} · {t.Titulo}"));

    public static string Pagina(PaginaTickets pagina)
    {
        var lista = Lista(pagina.Elementos, "No hay tickets que cumplan esos filtros.");
        return pagina.Total > pagina.Elementos.Count
            ? $"{lista}\n\nSe muestran {pagina.Elementos.Count} de {pagina.Total}: afina los filtros."
            : lista;
    }

    /// <summary>Respuesta de una escritura: qué pasó, cómo quedó y qué se puede hacer ahora.</summary>
    public static string Cambio(string hecho, TicketDetalle ticket)
    {
        var texto = new StringBuilder();
        texto.AppendLine(hecho);
        texto.AppendLine(
            $"{ticket.Clave} · {ticket.Prioridad} · {ticket.Tipo} · {ticket.Estado} · {ticket.Titulo}");
        Transiciones(texto, ticket.TransicionesDisponibles);
        return texto.ToString().TrimEnd();
    }

    public static string Detalle(TicketDetalle ticket)
    {
        var texto = new StringBuilder();
        Cabecera(texto, ticket);
        Resolucion(texto, ticket);
        texto.AppendLine().AppendLine("## Descripción");
        texto.AppendLine(ticket.Descripcion.Length == 0 ? "(sin descripción)" : ticket.Descripcion);
        Comentarios(texto, ticket.Comentarios);
        Transiciones(texto, ticket.TransicionesDisponibles);
        return texto.ToString().TrimEnd();
    }

    private static void Cabecera(StringBuilder texto, TicketDetalle ticket)
    {
        var responsable = ticket.Responsable is null ? "sin responsable" : Persona(ticket.Responsable);
        var etiquetas = ticket.Etiquetas.Count == 0 ? "ninguna" : string.Join(", ", ticket.Etiquetas);

        texto.AppendLine($"# {ticket.Clave} · {ticket.Titulo}");
        texto.AppendLine($"Tipo: {ticket.Tipo} · Prioridad: {ticket.Prioridad} · Estado: {ticket.Estado}");
        texto.AppendLine($"Responsable: {responsable} · Informante: {Persona(ticket.Informante)}");
        texto.AppendLine($"Etiquetas: {etiquetas}");
        texto.AppendLine($"Creado: {Fecha(ticket.CreadoEl)} · Actualizado: {Fecha(ticket.ActualizadoEl)}");
    }

    private static void Resolucion(StringBuilder texto, TicketDetalle ticket)
    {
        if (ticket.ResueltoEl is not { } resueltoEl)
        {
            return;
        }

        var commit = ticket.CommitSolucion.Length == 0 ? "" : $" · Commit: {ticket.CommitSolucion}";
        texto.AppendLine($"Resuelto: {Fecha(resueltoEl)}{commit}");
        texto.AppendLine($"Resolución: {ticket.Resolucion}");
    }

    private static void Comentarios(StringBuilder texto, IReadOnlyList<ComentarioDto> comentarios)
    {
        texto.AppendLine().AppendLine(comentarios.Count > ComentariosVisibles
            ? $"## Comentarios (los últimos {ComentariosVisibles} de {comentarios.Count})"
            : "## Comentarios");

        if (comentarios.Count == 0)
        {
            texto.AppendLine("(sin comentarios)");
            return;
        }

        foreach (var comentario in comentarios.OrderBy(c => c.Fecha).TakeLast(ComentariosVisibles))
        {
            texto.AppendLine($"**{Persona(comentario.Autor)}** · {Fecha(comentario.Fecha)} · {comentario.Via}");
            texto.AppendLine(comentario.Texto).AppendLine();
        }
    }

    private static void Transiciones(StringBuilder texto, IReadOnlyList<TransicionDisponible> transiciones)
    {
        texto.AppendLine().AppendLine("## Transiciones disponibles");
        if (transiciones.Count == 0)
        {
            texto.AppendLine("(ninguna)");
            return;
        }

        foreach (var transicion in transiciones)
        {
            texto.AppendLine(
                $"- {transicion.Nombre} → estado «{transicion.EstadoDestino}»: {Exigencias(transicion)}");
        }
    }

    private static string Exigencias(TransicionDisponible transicion) =>
        (transicion.ExigeResolucion, transicion.ExigeMotivo) switch
        {
            (true, true) => "exige nota de resolución y motivo",
            (true, false) => "exige nota de resolución (el commit es opcional)",
            (false, true) => "exige motivo",
            _ => "no exige datos"
        };

    private static string Persona(PersonaDto persona) => $"{persona.Nombre} ({persona.Alias})";

    private static string Fecha(DateTime fecha) =>
        fecha.ToString("yyyy-MM-dd HH:mm 'UTC'", CultureInfo.InvariantCulture);
}
