namespace Viamatica.Tickets.Dominio.Puertos;

/// <summary>Los tokens que devuelve se pueden modificar y pasar a <see cref="GuardarAsync"/>.</summary>
public interface IRepositorioTokens
{
    Task<TokenAcceso?> BuscarPorHashAsync(string hash);

    Task<TokenAcceso?> BuscarPorIdAsync(int id);

    /// <summary>Los personales sin revocar de un usuario.</summary>
    Task<IReadOnlyList<TokenAcceso>> ListarPersonalesAsync(int usuarioId);

    Task AgregarAsync(TokenAcceso token);

    Task GuardarAsync(TokenAcceso token);

    /// <summary>Revoca de una vez los tokens de un usuario: sin tipo, todos; salvo el indicado.</summary>
    Task RevocarDeUsuarioAsync(int usuarioId, TipoToken? tipo = null, int? exceptoId = null);
}
