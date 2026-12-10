namespace Viamatica.Tickets.Dominio.Puertos;

public interface IRepositorioUsuarios
{
    Task<IReadOnlyList<Usuario>> ListarAsync();

    Task<Usuario?> BuscarPorAliasAsync(string alias);

    Task<Usuario?> BuscarPorIdAsync(int id);
}
