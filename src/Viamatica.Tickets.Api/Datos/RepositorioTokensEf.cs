using Microsoft.EntityFrameworkCore;
using Viamatica.Tickets.Dominio;
using Viamatica.Tickets.Dominio.Entidades;
using Viamatica.Tickets.Dominio.Puertos;

namespace Viamatica.Tickets.Api.Datos;

public class RepositorioTokensEf(TicketsDbContext db) : IRepositorioTokens
{
    public Task<TokenAcceso?> BuscarPorHashAsync(string hash) => db.Tokens.FirstOrDefaultAsync(t => t.Hash == hash);

    public Task<TokenAcceso?> BuscarPorIdAsync(int id) => db.Tokens.FirstOrDefaultAsync(t => t.Id == id);

    public async Task<IReadOnlyList<TokenAcceso>> ListarPersonalesAsync(int usuarioId) =>
        await db.Tokens.AsNoTracking()
            .Where(t => t.UsuarioId == usuarioId && t.Tipo == TipoToken.Personal && !t.Revocado)
            .ToListAsync();

    public async Task AgregarAsync(TokenAcceso token)
    {
        db.Tokens.Add(token);
        await db.SaveChangesAsync();
    }

    public async Task GuardarAsync(TokenAcceso token) => await db.SaveChangesAsync();

    public async Task RevocarDeUsuarioAsync(int usuarioId, TipoToken? tipo = null, int? exceptoId = null)
    {
        var consulta = db.Tokens.Where(t => t.UsuarioId == usuarioId && !t.Revocado);
        if (tipo is { } buscado) consulta = consulta.Where(t => t.Tipo == buscado);
        if (exceptoId is { } excepto) consulta = consulta.Where(t => t.Id != excepto);

        // Una sola instrucción: o se revocan todos o ninguno.
        await consulta.ExecuteUpdateAsync(c => c.SetProperty(t => t.Revocado, true));
    }
}
