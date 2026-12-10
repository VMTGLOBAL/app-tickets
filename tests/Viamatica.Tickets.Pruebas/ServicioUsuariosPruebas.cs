namespace Viamatica.Tickets.Pruebas;

public class ServicioUsuariosPruebas
{
    private const string SoloAdministrador = "Solo un administrador puede hacer esto.";
    private const string ClaveNueva = "otra-clave-de-prueba";

    private readonly Escenario _escenario = new();
    private ServicioUsuarios Servicio => _escenario.ServicioUsuarios;
    private Actor Admin => _escenario.ActorAdmin;
    private Actor Miembro => _escenario.ActorPersona;

    private static CrearUsuarioSolicitud Nuevo(string alias = "srivas", string clave = ClaveNueva) =>
        new(alias, "Sofía Rivas", "srivas@ejemplo.ec", clave, EsAdministrador: false);

    private async Task<string> IniciarSesionAsync(Usuario usuario) =>
        (await _escenario.ServicioAcceso.IngresarAsync(usuario.Alias, Escenario.ClaveDePrueba, Escenario.Fecha)).Token;

    private async Task<string> CrearPersonalAsync(Actor actor) =>
        (await _escenario.ServicioTokens.CrearAsync(
            new CrearTokenSolicitud("Mi agente"), actor, Escenario.Fecha)).Token;

    [Fact]
    public async Task Lista_solo_los_usuarios_activos_por_nombre()
    {
        var usuarios = await Servicio.ListarAsync();

        Assert.Equal(["admin", "lparedes", "mcedeno"], usuarios.Select(u => u.Alias));
    }

    [Fact]
    public async Task El_perfil_dice_si_es_administrador()
    {
        var perfil = await Servicio.PerfilAsync(Admin);

        Assert.Equal(("admin", true), (perfil.Alias, perfil.EsAdministrador));
    }

    // R26

    [Fact]
    public async Task R26_un_administrador_crea_un_usuario_que_puede_ingresar()
    {
        var creado = await Servicio.CrearAsync(Nuevo(), Admin);
        var ingreso = await _escenario.ServicioAcceso.IngresarAsync("srivas", ClaveNueva, Escenario.Fecha);

        Assert.Equal(("srivas", false), (creado.Alias, creado.EsAdministrador));
        Assert.Equal("srivas", ingreso.Usuario.Alias);
    }

    [Fact]
    public async Task R26_un_miembro_no_administra_usuarios()
    {
        Func<Task>[] acciones =
        [
            () => Servicio.CrearAsync(Nuevo(), Miembro),
            () => Servicio.ListarTodosAsync(Miembro),
            () => Servicio.RestablecerClaveAsync("lparedes", new RestablecerClaveSolicitud(ClaveNueva), Miembro),
            () => Servicio.CambiarActivoAsync("lparedes", new CambiarActivoSolicitud(false), Miembro),
        ];

        foreach (var accion in acciones)
        {
            var error = await Assert.ThrowsAsync<NoAutorizado>(accion);
            Assert.Equal(SoloAdministrador, error.Message);
        }

        Assert.Equal(4, _escenario.Usuarios.Usuarios.Count);
        Assert.Equal(0, _escenario.Usuarios.Guardados);
    }

    [Fact]
    public async Task Un_alias_no_se_repite()
    {
        var error = await Assert.ThrowsAsync<ErrorDominio>(() => Servicio.CrearAsync(Nuevo("mcedeno"), Admin));

        Assert.Equal("Ya existe un usuario con el alias «mcedeno». Usa otro.", error.Message);
    }

    [Fact]
    public async Task R21_no_se_crea_un_usuario_con_una_clave_corta()
    {
        var error = await Assert.ThrowsAsync<ErrorDominio>(
            () => Servicio.CrearAsync(Nuevo(clave: "1234567"), Admin));

        Assert.Equal("La clave debe tener al menos 8 caracteres.", error.Message);
        Assert.Equal(4, _escenario.Usuarios.Usuarios.Count);
    }

    [Fact]
    public async Task Restablecer_la_clave_cierra_sus_sesiones_pero_no_sus_tokens_personales()
    {
        var sesion = await IniciarSesionAsync(_escenario.Persona);
        var personal = await CrearPersonalAsync(Miembro);

        await Servicio.RestablecerClaveAsync("mcedeno", new RestablecerClaveSolicitud(ClaveNueva), Admin);

        await Assert.ThrowsAsync<NoAutenticado>(
            () => _escenario.ServicioAcceso.IdentificarAsync(sesion, Escenario.Fecha));
        await _escenario.ServicioAcceso.IdentificarAsync(personal, Escenario.Fecha);
        await _escenario.ServicioAcceso.IngresarAsync("mcedeno", ClaveNueva, Escenario.Fecha);
    }

    [Fact]
    public async Task R26_desactivar_revoca_todos_los_tokens()
    {
        await IniciarSesionAsync(_escenario.Persona);
        await CrearPersonalAsync(Miembro);

        await Servicio.CambiarActivoAsync("mcedeno", new CambiarActivoSolicitud(false), Admin);

        Assert.False(_escenario.Persona.Activo);
        Assert.All(_escenario.Tokens.Tokens, t => Assert.True(t.Revocado));
    }

    [Fact]
    public async Task Reactivar_permite_ingresar_de_nuevo()
    {
        await Servicio.CambiarActivoAsync("exsocio", new CambiarActivoSolicitud(true), Admin);

        var ingreso = await _escenario.ServicioAcceso.IngresarAsync(
            "exsocio", Escenario.ClaveDePrueba, Escenario.Fecha);

        Assert.Equal("exsocio", ingreso.Usuario.Alias);
    }

    [Fact]
    public async Task R26_un_administrador_no_se_desactiva_a_si_mismo()
    {
        var error = await Assert.ThrowsAsync<ErrorDominio>(
            () => Servicio.CambiarActivoAsync("admin", new CambiarActivoSolicitud(false), Admin));

        Assert.Equal("No puedes desactivarte a ti mismo. Pide a otro administrador que lo haga.", error.Message);
        Assert.True(_escenario.Administrador.Activo);
    }

    [Fact]
    public async Task Cambiar_a_un_usuario_que_no_existe_no_se_encuentra()
    {
        var error = await Assert.ThrowsAsync<NoEncontrado>(
            () => Servicio.CambiarActivoAsync("nadie", new CambiarActivoSolicitud(true), Admin));

        Assert.Equal("No existe el usuario «nadie».", error.Message);
    }
}
