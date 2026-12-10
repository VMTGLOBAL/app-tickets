using Microsoft.EntityFrameworkCore;
using Viamatica.Tickets.Dominio.Entidades;
using Viamatica.Tickets.Dominio.Puertos;

namespace Viamatica.Tickets.Api.Datos;

public class RepositorioUsuariosEf(TicketsDbContext db) : IRepositorioUsuarios
{
    public async Task<IReadOnlyList<Usuario>> ListarAsync() => await db.Usuarios.AsNoTracking().ToListAsync();

    public Task<Usuario?> BuscarPorAliasAsync(string alias) =>
        db.Usuarios.AsNoTracking().FirstOrDefaultAsync(u => u.Alias == alias);

    public Task<Usuario?> BuscarPorIdAsync(int id) =>
        db.Usuarios.AsNoTracking().FirstOrDefaultAsync(u => u.Id == id);
}
