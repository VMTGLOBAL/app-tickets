using Microsoft.EntityFrameworkCore;
using Viamatica.Tickets.Dominio.Entidades;
using Viamatica.Tickets.Dominio.Errores;

namespace Viamatica.Tickets.Api.Datos;

/// <summary>Carga tickets con su historia, sobre usuarios y proyectos ya guardados.</summary>
public class SembradorTickets(TicketsDbContext db)
{
    public async Task<int> SembrarAsync(IReadOnlyList<TicketSemilla> semillas, string archivo)
    {
        if (semillas.Count == 0) return 0;

        var usuarios = await db.Usuarios.ToDictionaryAsync(u => u.Alias);
        var proyectos = await db.Proyectos.Include(p => p.Estados).Include(p => p.Transiciones)
            .AsSplitQuery().ToDictionaryAsync(p => p.Clave);
        var claves = (await db.Tickets.Select(t => t.Clave).ToListAsync()).ToHashSet();
        var ordenes = await db.Tickets.GroupBy(t => t.EstadoId)
            .Select(g => new { g.Key, Ultimo = g.Max(t => t.Orden) })
            .ToDictionaryAsync(g => g.Key, g => g.Ultimo);

        // Primero los que traen número, para que los demás tomen los siguientes.
        foreach (var s in semillas.OrderBy(t => t.Proyecto).ThenBy(t => t.Numero ?? int.MaxValue))
        {
            LectorSemillas.Intentar($"{archivo}, ticket «{s.Titulo}»", () =>
            {
                var proyecto = proyectos.GetValueOrDefault(s.Proyecto)
                    ?? throw new NoEncontrado($"No existe el proyecto {s.Proyecto}.");
                var ticket = Armar(s, proyecto, usuarios, ordenes);
                if (!claves.Add(ticket.Clave)) throw new ErrorDominio($"El número {ticket.Clave} está repetido.");
                db.Tickets.Add(ticket);
            });
        }

        await db.SaveChangesAsync();
        return semillas.Count;
    }

    private static Ticket Armar(
        TicketSemilla s, Proyecto proyecto, Dictionary<string, Usuario> usuarios, Dictionary<int, int> ordenes)
    {
        var estadoId = proyecto.EstadoPorNombre(s.Estado).Id;
        ordenes[estadoId] = ordenes.GetValueOrDefault(estadoId) + 1;

        var ticket = Ticket.Importar(proyecto, new TicketImportado(
            s.Numero ?? proyecto.SiguienteNumero, s.Tipo, s.Titulo, s.Descripcion, s.Prioridad, s.Estado,
            LectorSemillas.Buscar(usuarios, s.Informante),
            s.Responsable is null ? null : LectorSemillas.Buscar(usuarios, s.Responsable),
            s.Etiquetas, ordenes[estadoId], Utc(s.CreadoEl),
            s.ResueltoEl is { } resuelto ? Utc(resuelto) : null,
            s.Resolucion, s.Commit));

        Comentar(ticket, proyecto, s.Comentarios ?? [], usuarios);
        return ticket;
    }

    private static void Comentar(
        Ticket ticket, Proyecto proyecto, List<ComentarioSemilla> comentarios, Dictionary<string, Usuario> usuarios)
    {
        foreach (var c in comentarios.OrderBy(c => c.Fecha))
        {
            var actualizado = ticket.ActualizadoEl;
            var autor = LectorSemillas.Buscar(usuarios, c.Autor);
            ticket.Comentar(proyecto, c.Texto, autor, Ticket.ViaSemilla, Utc(c.Fecha));
            if (actualizado > ticket.ActualizadoEl) ticket.ActualizadoEl = actualizado;
        }
    }

    private static DateTime Utc(DateTime fecha) => fecha.Kind == DateTimeKind.Unspecified
        ? DateTime.SpecifyKind(fecha, DateTimeKind.Utc)
        : fecha.ToUniversalTime();
}
