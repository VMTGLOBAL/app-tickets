namespace Viamatica.Tickets.Dominio;

// Usuarios

public record PersonaDto(string Alias, string Nombre);

public record UsuarioDto(string Alias, string Nombre, string Correo, TipoUsuario Tipo);

// Proyectos y flujo

public record CrearProyectoSolicitud(string Clave, string Nombre, string? Descripcion, string Lider);

public record ProyectoDto(string Clave, string Nombre, string Descripcion, PersonaDto Lider, bool Archivado);

public record ConteoCategorias(int PorHacer, int EnCurso, int Hecho);

public record ProyectoResumen(
    string Clave,
    string Nombre,
    string Descripcion,
    PersonaDto Lider,
    bool Archivado,
    ConteoCategorias Conteos);

public record EstadoDto(int Id, string Nombre, CategoriaEstado Categoria, int Orden, bool EsInicial);

public record TransicionDto(int Id, string Nombre, string Origen, string Destino);

public record FlujoDto(IReadOnlyList<EstadoDto> Estados, IReadOnlyList<TransicionDto> Transiciones);

public record AgregarEstadoSolicitud(string Nombre, CategoriaEstado Categoria);

public record ActualizarEstadoSolicitud(string Nombre, CategoriaEstado Categoria, int Orden);

public record AgregarTransicionSolicitud(string Nombre, string Origen, string Destino);

// Tickets

public record CrearTicketSolicitud(
    string Proyecto,
    TipoTicket Tipo,
    string Titulo,
    string? Descripcion = null,
    Prioridad? Prioridad = null,
    IReadOnlyList<string>? Etiquetas = null);

/// <summary>Solo cambia los campos que llegan.</summary>
public record EditarTicketSolicitud(
    string? Titulo = null,
    string? Descripcion = null,
    TipoTicket? Tipo = null,
    Prioridad? Prioridad = null,
    IReadOnlyList<string>? Etiquetas = null);

public record AsignarSolicitud(string? Responsable);

public record TransicionSolicitud(
    string EstadoDestino,
    string? Resolucion = null,
    string? Commit = null,
    string? Motivo = null);

public record ComentarioSolicitud(string Texto);

public record ComentarioDto(PersonaDto Autor, string Texto, DateTime Fecha);

public record CambioDto(PersonaDto Autor, DateTime Fecha, string Campo, string ValorAnterior, string ValorNuevo);

public record TransicionDisponible(
    string Nombre,
    string EstadoDestino,
    CategoriaEstado CategoriaDestino,
    bool ExigeResolucion,
    bool ExigeMotivo);

public record TicketResumen(
    string Clave,
    TipoTicket Tipo,
    string Titulo,
    Prioridad Prioridad,
    string Estado,
    CategoriaEstado Categoria,
    PersonaDto? Responsable,
    IReadOnlyList<string> Etiquetas,
    int Orden,
    DateTime ActualizadoEl);

public record TicketDetalle(
    string Clave,
    TipoTicket Tipo,
    string Titulo,
    Prioridad Prioridad,
    string Estado,
    CategoriaEstado Categoria,
    PersonaDto? Responsable,
    IReadOnlyList<string> Etiquetas,
    int Orden,
    DateTime ActualizadoEl,
    string Proyecto,
    string Descripcion,
    PersonaDto Informante,
    DateTime CreadoEl,
    DateTime? ResueltoEl,
    string Resolucion,
    string CommitSolucion,
    IReadOnlyList<ComentarioDto> Comentarios,
    IReadOnlyList<CambioDto> Historial,
    IReadOnlyList<TransicionDisponible> TransicionesDisponibles);

public record FiltroTickets(
    string? Proyecto = null,
    string? Estado = null,
    CategoriaEstado? Categoria = null,
    TipoTicket? Tipo = null,
    Prioridad? Prioridad = null,
    string? Responsable = null,
    string? Etiqueta = null,
    string? Texto = null,
    int? Pagina = null,
    int? Tamano = null);

public record PaginaTickets(IReadOnlyList<TicketResumen> Elementos, int Pagina, int Tamano, int Total);

public record ColumnaTablero(string Estado, CategoriaEstado Categoria, IReadOnlyList<TicketResumen> Tickets);

public record TableroDto(string Proyecto, IReadOnlyList<ColumnaTablero> Columnas);

// Errores

public record RespuestaError(string Mensaje);
