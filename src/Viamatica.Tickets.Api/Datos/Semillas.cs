using Viamatica.Tickets.Dominio;

namespace Viamatica.Tickets.Api.Datos;

// Formato de los archivos de data/ (sección 7 del modelo).

public record UsuarioSemilla(
    string Alias, string Nombre, string? Correo, bool EsAdministrador, bool Activo, string? ClaveInicial);

public record ProyectoSemilla(
    string Clave,
    string Nombre,
    string? Descripcion,
    string Lider,
    List<EstadoSemilla> Estados,
    List<TransicionSemilla> Transiciones);

public record EstadoSemilla(string Nombre, CategoriaEstado Categoria, int Orden, bool EsInicial);

public record TransicionSemilla(string Nombre, string Origen, string Destino);

public record TicketSemilla(
    string Proyecto,
    int? Numero,
    TipoTicket Tipo,
    string Titulo,
    string? Descripcion,
    Prioridad Prioridad,
    string Estado,
    string Informante,
    string? Responsable,
    List<string>? Etiquetas,
    DateTime CreadoEl,
    DateTime? ResueltoEl,
    string? Resolucion,
    string? Commit,
    List<ComentarioSemilla>? Comentarios);

public record ComentarioSemilla(string Autor, string Texto, DateTime Fecha);
