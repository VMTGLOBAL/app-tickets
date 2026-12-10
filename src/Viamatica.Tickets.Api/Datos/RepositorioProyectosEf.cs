using Microsoft.EntityFrameworkCore;
using Viamatica.Tickets.Dominio.Entidades;
using Viamatica.Tickets.Dominio.Puertos;

namespace Viamatica.Tickets.Api.Datos;

public class RepositorioProyectosEf(TicketsDbContext db) : IConsultaProyectos, IRepositorioProyectos
{
    public async Task<IReadOnlyList<Proyecto>> ListarAsync() => await ConFlujo().AsNoTracking().ToListAsync();

    public Task<Proyecto?> LeerPorClaveAsync(string clave) =>
        ConFlujo().AsNoTracking().FirstOrDefaultAsync(p => p.Clave == clave);

    public Task<Proyecto?> LeerPorIdAsync(int id) =>
        ConFlujo().AsNoTracking().FirstOrDefaultAsync(p => p.Id == id);

    public async Task<IReadOnlyList<ConteoEstado>> ContarTicketsPorEstadoAsync() =>
        await db.Tickets
            .GroupBy(t => t.EstadoId)
            .Select(grupo => new ConteoEstado(grupo.Key, grupo.Count()))
            .ToListAsync();

    public Task<Proyecto?> BuscarParaEditarAsync(string clave) =>
        ConFlujo().FirstOrDefaultAsync(p => p.Clave == clave);

    public async Task GuardarAsync(Proyecto proyecto)
    {
        if (db.Entry(proyecto).State == EntityState.Detached) db.Proyectos.Add(proyecto);
        await db.SaveChangesAsync();
    }

    private IQueryable<Proyecto> ConFlujo() =>
        db.Proyectos.Include(p => p.Estados).Include(p => p.Transiciones).AsSplitQuery();
}
