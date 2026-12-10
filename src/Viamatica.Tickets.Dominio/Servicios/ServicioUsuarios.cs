namespace Viamatica.Tickets.Dominio.Servicios;

/// <summary>Listar usuarios y, como administrador, crearlos y cambiarles la clave o el acceso.</summary>
public class ServicioUsuarios(
    IRepositorioUsuarios usuarios,
    IRepositorioTokens tokens,
    IProtectorClaves protector)
{
    public async Task<IReadOnlyList<UsuarioDto>> ListarAsync() =>
        [.. (await usuarios.ListarAsync())
            .Where(u => u.Activo)
            .OrderBy(u => u.Nombre)
            .Select(ADto)];

    /// <summary>Activos e inactivos: sin verlos, un administrador no podría reactivarlos.</summary>
    public async Task<IReadOnlyList<UsuarioAdministradoDto>> ListarTodosAsync(Actor actor)
    {
        actor.ExigirAdministrador();
        return [.. (await usuarios.ListarAsync())
            .OrderBy(u => u.Nombre)
            .Select(u => new UsuarioAdministradoDto(u.Alias, u.Nombre, u.Correo, u.EsAdministrador, u.Activo))];
    }

    public async Task<UsuarioDto> PerfilAsync(Actor actor) => ADto(await usuarios.UsuarioAsync(actor.UsuarioId));

    public async Task<UsuarioDto> CrearAsync(CrearUsuarioSolicitud solicitud, Actor actor)
    {
        actor.ExigirAdministrador();
        var clave = Usuario.ValidarClave(solicitud.ClaveInicial);
        var usuario = Usuario.Crear(
            solicitud.Alias, solicitud.Nombre, solicitud.Correo, solicitud.EsAdministrador, activo: true);
        if (await usuarios.BuscarPorAliasAsync(usuario.Alias) is not null)
        {
            throw new ErrorDominio($"Ya existe un usuario con el alias «{usuario.Alias}». Usa otro.");
        }

        usuario.AsignarClave(protector.Proteger(clave));
        await usuarios.AgregarAsync(usuario);
        return ADto(usuario);
    }

    /// <summary>Cierra las sesiones de ese usuario; sus tokens personales siguen vigentes.</summary>
    public async Task RestablecerClaveAsync(string alias, RestablecerClaveSolicitud solicitud, Actor actor)
    {
        actor.ExigirAdministrador();
        var clave = Usuario.ValidarClave(solicitud.ClaveNueva);
        var usuario = await usuarios.UsuarioParaEditarAsync(alias);

        await tokens.RevocarDeUsuarioAsync(usuario.Id, TipoToken.Sesion);
        usuario.AsignarClave(protector.Proteger(clave));
        await usuarios.GuardarAsync(usuario);
    }

    /// <summary>Regla R26: desactivar revoca todos los tokens.</summary>
    public async Task CambiarActivoAsync(string alias, CambiarActivoSolicitud solicitud, Actor actor)
    {
        actor.ExigirAdministrador();
        var usuario = await usuarios.UsuarioParaEditarAsync(alias);
        if (!solicitud.Activo)
        {
            if (usuario.Id == actor.UsuarioId)
            {
                throw new ErrorDominio("No puedes desactivarte a ti mismo. Pide a otro administrador que lo haga.");
            }

            await tokens.RevocarDeUsuarioAsync(usuario.Id);
        }

        usuario.Activo = solicitud.Activo;
        await usuarios.GuardarAsync(usuario);
    }

    private static UsuarioDto ADto(Usuario u) => new(u.Alias, u.Nombre, u.Correo, u.EsAdministrador);
}
