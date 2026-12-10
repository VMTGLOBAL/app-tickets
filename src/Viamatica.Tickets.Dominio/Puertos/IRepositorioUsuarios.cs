namespace Viamatica.Tickets.Dominio.Puertos;

public interface IRepositorioUsuarios
{
    Task<IReadOnlyList<Usuario>> ListarAsync();

    Task<Usuario?> BuscarPorAliasAsync(string alias);

    Task<Usuario?> BuscarPorIdAsync(int id);

    /// <summary>El usuario listo para modificarlo y guardarlo.</summary>
    Task<Usuario?> BuscarParaEditarAsync(string alias);

    Task AgregarAsync(Usuario usuario);

    Task GuardarAsync(Usuario usuario);
}
