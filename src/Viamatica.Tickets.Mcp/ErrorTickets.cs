namespace Viamatica.Tickets.Mcp;

/// <summary>Un fallo al hablar con la API. El mensaje se puede devolver tal cual al modelo.</summary>
public sealed class ErrorTickets(string mensaje) : Exception(mensaje);
