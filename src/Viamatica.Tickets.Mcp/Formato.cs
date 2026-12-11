using System.Globalization;
using System.Text;
using Viamatica.Tickets.Dominio;

namespace Viamatica.Tickets.Mcp;

/// <summary>Convierte las respuestas de la API en Markdown corto, pensado para un modelo.</summary>
public static class Formato
{
    private const int ComentariosVisibles = 5;
    private const int LargoEnHistorial = 120;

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

    public static string Proyectos(IReadOnlyList<ProyectoResumen> proyectos) =>
        proyectos.Count == 0
            ? "No hay proyectos."
            : string.Join('\n', proyectos.Select(p =>
                $"- {p.Clave} · {p.Nombre}{(p.Archivado ? " (archivado)" : "")} · líder {Persona(p.Lider)} · "
                + $"por hacer {p.Conteos.PorHacer}, en curso {p.Conteos.EnCurso}, hecho {p.Conteos.Hecho}"));

    public static string Flujo(string proyecto, FlujoDto flujo)
    {
        var texto = new StringBuilder();
        texto.AppendLine($"# Flujo de {proyecto.Trim().ToUpperInvariant()}");
        texto.AppendLine().AppendLine("## Estados");
        foreach (var estado in flujo.Estados.OrderBy(e => e.Orden))
        {
            var inicial = estado.EsInicial ? " · inicial" : "";
            texto.AppendLine($"- {estado.Nombre} · categoría {estado.Categoria}{inicial}");
        }

        texto.AppendLine().AppendLine("## Transiciones");
        foreach (var transicion in flujo.Transiciones)
        {
            texto.AppendLine($"- {transicion.Nombre}: {transicion.Origen} → {transicion.Destino}");
        }

        return texto.ToString().TrimEnd();
    }

    /// <summary>El ticket para decidir el siguiente paso: solo los últimos comentarios.</summary>
    public static string Detalle(TicketDetalle ticket) => Ticket(ticket, ComentariosVisibles).TrimEnd();

    /// <summary>El ticket entero: todos los comentarios y el historial.</summary>
    public static string Completo(TicketDetalle ticket)
    {
        var texto = new StringBuilder(Ticket(ticket, ticket.Comentarios.Count));
        Historial(texto, ticket.Historial);
        return texto.ToString().TrimEnd();
    }

    private static string Ticket(TicketDetalle ticket, int comentarios)
    {
        var texto = new StringBuilder();
        Cabecera(texto, ticket);
        Resolucion(texto, ticket);
        texto.AppendLine().AppendLine("## Descripción");
        texto.AppendLine(ticket.Descripcion.Length == 0 ? "(sin descripción)" : ticket.Descripcion);
        Comentarios(texto, ticket.Comentarios, comentarios);
        Transiciones(texto, ticket.TransicionesDisponibles);
        return texto.ToString();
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

    private static void Comentarios(
        StringBuilder texto, IReadOnlyList<ComentarioDto> comentarios, int visibles)
    {
        texto.AppendLine().AppendLine(comentarios.Count > visibles
            ? $"## Comentarios (los últimos {visibles} de {comentarios.Count})"
            : "## Comentarios");

        if (comentarios.Count == 0)
        {
            texto.AppendLine("(sin comentarios)");
            return;
        }

        foreach (var comentario in comentarios.OrderBy(c => c.Fecha).TakeLast(visibles))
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

    private static void Historial(StringBuilder texto, IReadOnlyList<CambioDto> historial)
    {
        texto.AppendLine().AppendLine("## Historial");
        if (historial.Count == 0)
        {
            texto.AppendLine("(sin cambios)");
            return;
        }

        foreach (var cambio in historial)
        {
            texto.AppendLine(
                $"- {Fecha(cambio.Fecha)} · {Persona(cambio.Autor)} · {cambio.Via} · {cambio.Campo}: "
                + $"«{EnUnaLinea(cambio.ValorAnterior)}» → «{EnUnaLinea(cambio.ValorNuevo)}»");
        }
    }

    /// <summary>Una descripción anterior ocupa varios párrafos y rompería la lista del historial.</summary>
    private static string EnUnaLinea(string valor)
    {
        var linea = valor.ReplaceLineEndings(" ");
        return linea.Length <= LargoEnHistorial ? linea : $"{linea[..LargoEnHistorial]}…";
    }

    private static string Persona(PersonaDto persona) => $"{persona.Nombre} ({persona.Alias})";

    private static string Fecha(DateTime fecha) =>
        fecha.ToString("yyyy-MM-dd HH:mm 'UTC'", CultureInfo.InvariantCulture);
}
