namespace Viamatica.Tickets.Pruebas.Dobles;

public class RepositorioTokensEnMemoria : IRepositorioTokens
{
    private int _ultimoId;

    public List<TokenAcceso> Tokens { get; } = [];

    /// <summary>Cuántas veces se guardó un token ya existente.</summary>
    public int Guardados { get; private set; }

    public Task<TokenAcceso?> BuscarPorHashAsync(string hash) =>
        Task.FromResult(Tokens.FirstOrDefault(t => t.Hash == hash));

    public Task<TokenAcceso?> BuscarPorIdAsync(int id) => Task.FromResult(Tokens.FirstOrDefault(t => t.Id == id));

    public Task<IReadOnlyList<TokenAcceso>> ListarPersonalesAsync(int usuarioId) =>
        Task.FromResult<IReadOnlyList<TokenAcceso>>(Tokens
            .Where(t => t.UsuarioId == usuarioId && t.Tipo == TipoToken.Personal && !t.Revocado)
            .ToList());

    public Task AgregarAsync(TokenAcceso token)
    {
        token.Id = ++_ultimoId;
        Tokens.Add(token);
        return Task.CompletedTask;
    }

    public Task GuardarAsync(TokenAcceso token)
    {
        Guardados++;
        return Task.CompletedTask;
    }

    public Task RevocarDeUsuarioAsync(int usuarioId, TipoToken? tipo = null, int? exceptoId = null)
    {
        foreach (var token in Tokens.Where(t =>
            t.UsuarioId == usuarioId && (tipo is null || t.Tipo == tipo) && t.Id != exceptoId))
        {
            token.Revocar();
        }

        return Task.CompletedTask;
    }
}
