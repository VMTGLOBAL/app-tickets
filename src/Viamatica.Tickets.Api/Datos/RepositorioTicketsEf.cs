using Microsoft.EntityFrameworkCore;
using Viamatica.Tickets.Dominio.Entidades;
using Viamatica.Tickets.Dominio.Errores;
using Viamatica.Tickets.Dominio.Puertos;

namespace Viamatica.Tickets.Api.Datos;

public class RepositorioTicketsEf(TicketsDbContext db) : IConsultaTickets, IRepositorioTickets
{
    public Task<Ticket?> LeerPorClaveAsync(string clave, bool conDetalle)
    {
        var consulta = conDetalle ? ConDetalle() : db.Tickets.Include(t => t.Etiquetas);
        return consulta.AsNoTracking().FirstOrDefaultAsync(t => t.Clave == clave);
    }

    public async Task<ResultadoTickets> ConsultarAsync(CriteriosTickets criterios)
    {
        var filtrados = Filtrar(criterios);
        var total = await filtrados.CountAsync();
        var elementos = await filtrados
            .OrderByDescending(t => t.ActualizadoEl)
            .ThenByDescending(t => t.Id)
            .Skip(criterios.Saltar)
            .Take(criterios.Tamano)
            .Include(t => t.Etiquetas)
            .AsSplitQuery()
            .ToListAsync();

        return new ResultadoTickets(elementos, total);
    }

    public async Task<IReadOnlyList<Ticket>> ListarAsync(CriteriosTickets criterios) =>
        await Filtrar(criterios).Include(t => t.Etiquetas).ToListAsync();

    public Task<Ticket?> BuscarParaEditarAsync(string clave) =>
        ConDetalle().FirstOrDefaultAsync(t => t.Clave == clave);

    public async Task AgregarAsync(Proyecto proyecto, Ticket ticket)
    {
        // El proyecto llega rastreado: su siguiente número se guarda en la misma transacción.
        db.Tickets.Add(ticket);
        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            db.ChangeTracker.Clear();
            throw new ConflictoDeNumero();
        }
    }

    public async Task GuardarAsync(Ticket ticket)
    {
        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            // Sin lo que quedó pendiente, quien reintente vuelve a leer el ticket tal como está.
            db.ChangeTracker.Clear();
            throw new ConflictoDeEdicion(ticket.Clave);
        }
    }

    public async Task<int> SiguienteOrdenAsync(int estadoId) =>
        (await db.Tickets.Where(t => t.EstadoId == estadoId).MaxAsync(t => (int?)t.Orden) ?? 0) + 1;

    private IQueryable<Ticket> ConDetalle() =>
        db.Tickets
            .Include(t => t.Etiquetas)
            .Include(t => t.Comentarios)
            .Include(t => t.Historial)
            .AsSplitQuery();

    private IQueryable<Ticket> Filtrar(CriteriosTickets c)
    {
        var consulta = db.Tickets.AsNoTracking();
        if (c.ProyectoId is { } proyecto) consulta = consulta.Where(t => t.ProyectoId == proyecto);
        if (c.EstadoIds is { } estados) consulta = consulta.Where(t => estados.Contains(t.EstadoId));
        if (c.Tipo is { } tipo) consulta = consulta.Where(t => t.Tipo == tipo);
        if (c.Prioridad is { } prioridad) consulta = consulta.Where(t => t.Prioridad == prioridad);
        if (c.ResponsableId is { } responsable) consulta = consulta.Where(t => t.ResponsableId == responsable);
        if (c.SinResponsable) consulta = consulta.Where(t => t.ResponsableId == null);
        if (c.Etiqueta is { } etiqueta) consulta = consulta.Where(t => t.Etiquetas.Any(e => e.Nombre == etiqueta));
        return c.Texto is { } texto ? Buscar(consulta, texto) : consulta;
    }

    // ToLower en ambos lados funciona en los tres motores. En SQLite solo iguala mayúsculas sin tilde.
    private static IQueryable<Ticket> Buscar(IQueryable<Ticket> consulta, string texto)
    {
        var buscado = texto.ToLower();
        return consulta.Where(t =>
            t.Clave.ToLower().Contains(buscado)
            || t.Titulo.ToLower().Contains(buscado)
            || t.Descripcion.ToLower().Contains(buscado));
    }
}
