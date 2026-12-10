namespace Viamatica.Tickets.Pruebas.Dobles;

public class RepositorioTicketsEnMemoria : IConsultaTickets, IRepositorioTickets
{
    private int _ultimoId;
    private int _comentariosLeidos;

    public List<Ticket> Tickets { get; } = [];

    /// <summary>Cuántas veces se guardó: una escritura que no guarda no sirve.</summary>
    public int Guardados { get; private set; }

    public Task<Ticket?> LeerPorClaveAsync(string clave, bool conDetalle) => PorClaveAsync(clave);

    public async Task<Ticket?> BuscarParaEditarAsync(string clave)
    {
        var ticket = await PorClaveAsync(clave);
        _comentariosLeidos = ticket?.Comentarios.Count ?? 0;
        return ticket;
    }

    /// <summary>Cuántas veces seguidas dirá que el ticket cambió antes de guardar.</summary>
    public int ConflictosAlGuardar { get; set; }

    /// <summary>Cuántas veces seguidas dirá que otro tomó el número.</summary>
    public int ConflictosPendientes { get; set; }

    public Task AgregarAsync(Proyecto proyecto, Ticket ticket)
    {
        if (ConflictosPendientes > 0)
        {
            ConflictosPendientes--;
            throw new ConflictoDeNumero();
        }

        Agregar(ticket);
        Guardados++;
        return Task.CompletedTask;
    }

    public Task GuardarAsync(Ticket ticket)
    {
        if (ConflictosAlGuardar > 0)
        {
            ConflictosAlGuardar--;
            // Como la transacción: lo que no se guardó se descarta.
            ticket.Comentarios.RemoveRange(_comentariosLeidos, ticket.Comentarios.Count - _comentariosLeidos);
            throw new ConflictoDeEdicion(ticket.Clave);
        }

        Guardados++;
        return Task.CompletedTask;
    }

    public Task<int> SiguienteOrdenAsync(int estadoId) =>
        Task.FromResult(Tickets.Where(t => t.EstadoId == estadoId).Select(t => t.Orden).DefaultIfEmpty(0).Max() + 1);

    public Task<ResultadoTickets> ConsultarAsync(CriteriosTickets criterios)
    {
        var filtrados = Filtrar(criterios)
            .OrderByDescending(t => t.ActualizadoEl)
            .ThenByDescending(t => t.Id)
            .ToList();
        var pagina = filtrados.Skip(criterios.Saltar).Take(criterios.Tamano).ToList();
        return Task.FromResult(new ResultadoTickets(pagina, filtrados.Count));
    }

    public Task<IReadOnlyList<Ticket>> ListarAsync(CriteriosTickets criterios) =>
        Task.FromResult<IReadOnlyList<Ticket>>(Filtrar(criterios).ToList());

    public Ticket Agregar(Ticket ticket)
    {
        ticket.Id = ++_ultimoId;
        Tickets.Add(ticket);
        return ticket;
    }

    private Task<Ticket?> PorClaveAsync(string clave) =>
        Task.FromResult(Tickets.FirstOrDefault(t => t.Clave == clave));

    private IEnumerable<Ticket> Filtrar(CriteriosTickets c) => Tickets.Where(t =>
        (c.ProyectoId is null || t.ProyectoId == c.ProyectoId)
        && (c.EstadoIds is null || c.EstadoIds.Contains(t.EstadoId))
        && (c.Tipo is null || t.Tipo == c.Tipo)
        && (c.Prioridad is null || t.Prioridad == c.Prioridad)
        && (c.ResponsableId is null || t.ResponsableId == c.ResponsableId)
        && (!c.SinResponsable || t.ResponsableId is null)
        && (c.Etiqueta is null || t.Etiquetas.Any(e => e.Nombre == c.Etiqueta))
        && (c.Texto is null || Contiene(t, c.Texto)));

    private static bool Contiene(Ticket ticket, string texto) =>
        new[] { ticket.Clave, ticket.Titulo, ticket.Descripcion }
            .Any(v => v.Contains(texto, StringComparison.OrdinalIgnoreCase));
}
