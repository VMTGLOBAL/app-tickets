namespace Viamatica.Tickets.Dominio.Puertos;

/// <summary>Filtros ya resueltos a Ids. Un valor nulo no filtra.</summary>
public record CriteriosTickets
{
    public int? ProyectoId { get; init; }
    public IReadOnlyCollection<int>? EstadoIds { get; init; }
    public TipoTicket? Tipo { get; init; }
    public Prioridad? Prioridad { get; init; }
    public int? ResponsableId { get; init; }
    public bool SinResponsable { get; init; }
    public string? Etiqueta { get; init; }

    /// <summary>Se busca en clave, título y descripción, sin distinguir mayúsculas.</summary>
    public string? Texto { get; init; }

    public int Pagina { get; init; } = 1;
    public int Tamano { get; init; } = 20;

    /// <summary>Cuántos resultados quedan antes de la página pedida, sin desbordar.</summary>
    public int Saltar => (int)Math.Min((long)(Pagina - 1) * Tamano, int.MaxValue);
}

public record ResultadoTickets(IReadOnlyList<Ticket> Elementos, int Total);

/// <summary>Lecturas de tickets. Lo que devuelven no se modifica.</summary>
public interface IConsultaTickets
{
    /// <summary>Con <paramref name="conDetalle"/> incluye comentarios e historial.</summary>
    Task<Ticket?> LeerPorClaveAsync(string clave, bool conDetalle);

    /// <summary>Una página, con los actualizados más recientes primero. No carga el detalle.</summary>
    Task<ResultadoTickets> ConsultarAsync(CriteriosTickets criterios);

    /// <summary>Todos los que cumplen los criterios, sin paginar ni cargar el detalle.</summary>
    Task<IReadOnlyList<Ticket>> ListarAsync(CriteriosTickets criterios);
}
