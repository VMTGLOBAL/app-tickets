namespace Viamatica.Tickets.Dominio.Servicios;

public class ServicioUsuarios(IRepositorioUsuarios usuarios)
{
    public async Task<IReadOnlyList<UsuarioDto>> ListarAsync() =>
        [.. (await usuarios.ListarAsync())
            .Where(u => u.Activo)
            .OrderBy(u => u.Nombre)
            .Select(u => new UsuarioDto(u.Alias, u.Nombre, u.Correo, u.Tipo))];

    /// <summary>Reglas R19 y R20: da el usuario que respalda una escritura.</summary>
    /// <param name="exigirIntegracion">Verdadero cuando el alias viene de una clave de API.</param>
    public async Task<Usuario> ResolverActorAsync(string? alias, bool exigirIntegracion = false)
    {
        if (string.IsNullOrWhiteSpace(alias))
        {
            throw new ActorNoValido("Para escribir indica quién actúa con la cabecera X-Usuario o X-Api-Key.");
        }

        var usuario = await usuarios.BuscarPorAliasAsync(alias.Trim().ToLowerInvariant())
            ?? throw new ActorNoValido($"El usuario «{alias}» no existe.");
        if (!usuario.Activo) throw new ActorNoValido($"El usuario «{usuario.Alias}» está inactivo.");
        if (exigirIntegracion && usuario.Tipo != TipoUsuario.Integracion)
        {
            throw new ActorNoValido("La clave de API debe estar asociada a un usuario de tipo Integración.");
        }

        return usuario;
    }
}
