using System.ComponentModel;
using ModelContextProtocol.Server;

namespace Viamatica.Tickets.Mcp.Prompts;

/// <summary>Plantillas que la persona invoca.</summary>
[McpServerPromptType]
public sealed class PromptsTickets
{
    [McpServerPrompt(Name = "atender_ticket", Title = "Atender un ticket")]
    [Description("Lee un ticket, reproduce el problema y propone un plan antes de cambiar código.")]
    public static string AtenderTicket(
        [Description("Clave del ticket, por ejemplo VIA-12.")] string clave) =>
        $"""
        Atiende el ticket {clave}.

        1. Léelo con la herramienta ver_ticket.
        2. Reproduce el problema. Si no lo consigues, dilo y explica qué probaste.
        3. Propón un plan corto y espera mi aprobación antes de cambiar código.

        El ticket se cierra con cambiar_estado, con una nota de resolución y el commit, y solo
        después de que pasen las pruebas.
        """;

    [McpServerPrompt(Name = "reportar_error", Title = "Reportar un error")]
    [Description("Redacta un ticket de tipo Error y lo crea solo cuando lo confirmes.")]
    public static string ReportarError(
        [Description("Qué falla, en una o dos frases.")] string resumen) =>
        $"""
        Quiero reportar este error: {resumen}

        Redacta un ticket de tipo Error con un título concreto y una descripción con las secciones
        «Qué pasa», «Cómo verlo» y «Qué se espera». Pregúntame lo que te falte; no inventes pasos.
        Muéstrame el borrador, con el proyecto y la prioridad que propones, y créalo con crear_ticket
        solo después de que yo lo confirme.
        """;
}
