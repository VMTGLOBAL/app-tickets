namespace Viamatica.Tickets.Pruebas.Dobles;

public class RepositorioUsuariosEnMemoria : IRepositorioUsuarios
{
    public List<Usuario> Usuarios { get; } = [];

    public int Guardados { get; private set; }

    public Task<IReadOnlyList<Usuario>> ListarAsync() => Task.FromResult<IReadOnlyList<Usuario>>(Usuarios);

    public Task<Usuario?> BuscarPorAliasAsync(string alias) =>
        Task.FromResult(Usuarios.FirstOrDefault(u => u.Alias == alias));

    public Task<Usuario?> BuscarPorIdAsync(int id) => Task.FromResult(Usuarios.FirstOrDefault(u => u.Id == id));

    public Task<Usuario?> BuscarParaEditarAsync(string alias) => BuscarPorAliasAsync(alias);

    public Task AgregarAsync(Usuario usuario)
    {
        usuario.Id = Usuarios.Count == 0 ? 1 : Usuarios.Max(u => u.Id) + 1;
        Usuarios.Add(usuario);
        return Task.CompletedTask;
    }

    public Task GuardarAsync(Usuario usuario)
    {
        Guardados++;
        return Task.CompletedTask;
    }
}
