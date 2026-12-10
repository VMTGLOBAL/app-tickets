namespace Viamatica.Tickets.Pruebas.Dobles;

public class RepositorioUsuariosEnMemoria : IRepositorioUsuarios
{
    public List<Usuario> Usuarios { get; } = [];

    public Task<IReadOnlyList<Usuario>> ListarAsync() => Task.FromResult<IReadOnlyList<Usuario>>(Usuarios);

    public Task<Usuario?> BuscarPorAliasAsync(string alias) =>
        Task.FromResult(Usuarios.FirstOrDefault(u => u.Alias == alias));

    public Task<Usuario?> BuscarPorIdAsync(int id) => Task.FromResult(Usuarios.FirstOrDefault(u => u.Id == id));
}
