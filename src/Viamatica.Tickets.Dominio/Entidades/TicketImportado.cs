namespace Viamatica.Tickets.Dominio.Entidades;

/// <summary>Un ticket que ya tiene historia y se carga tal como viene, sin pasar por las transiciones.</summary>
public record TicketImportado(
    int Numero,
    TipoTicket Tipo,
    string Titulo,
    string? Descripcion,
    Prioridad Prioridad,
    string Estado,
    Usuario Informante,
    Usuario? Responsable,
    IReadOnlyList<string>? Etiquetas,
    int Orden,
    DateTime CreadoEl,
    DateTime? ResueltoEl,
    string? Resolucion,
    string? Commit);
