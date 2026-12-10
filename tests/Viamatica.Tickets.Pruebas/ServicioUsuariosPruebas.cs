namespace Viamatica.Tickets.Pruebas;

public class ServicioUsuariosPruebas
{
    private readonly Escenario _escenario = new();

    [Fact]
    public async Task R19_una_escritura_identifica_al_usuario_que_actua()
    {
        var actor = await _escenario.ServicioUsuarios.ResolverActorAsync(" MCedeno ");

        Assert.Equal(_escenario.Persona.Id, actor.Id);
    }

    [Theory]
    [InlineData(null, "Para escribir indica quién actúa con la cabecera X-Usuario o X-Api-Key.")]
    [InlineData("  ", "Para escribir indica quién actúa con la cabecera X-Usuario o X-Api-Key.")]
    [InlineData("nadie", "El usuario «nadie» no existe.")]
    public async Task R19_sin_actor_no_hay_escritura(string? alias, string mensaje)
    {
        var error = await Assert.ThrowsAsync<ActorNoValido>(
            () => _escenario.ServicioUsuarios.ResolverActorAsync(alias));

        Assert.Equal(mensaje, error.Message);
    }

    [Fact]
    public async Task R20_un_usuario_activo_puede_actuar()
    {
        var actor = await _escenario.ServicioUsuarios.ResolverActorAsync("claude");

        Assert.True(actor.Activo);
        Assert.Equal(_escenario.Integracion.Id, actor.Id);
    }

    [Fact]
    public async Task R20_el_actor_debe_estar_activo()
    {
        var error = await Assert.ThrowsAsync<ActorNoValido>(
            () => _escenario.ServicioUsuarios.ResolverActorAsync("exsocio"));

        Assert.Equal("El usuario «exsocio» está inactivo.", error.Message);
    }

    [Fact]
    public async Task Una_clave_de_API_solo_vale_para_una_integracion()
    {
        var servicio = _escenario.ServicioUsuarios;

        var integracion = await servicio.ResolverActorAsync("claude", exigirIntegracion: true);
        var error = await Assert.ThrowsAsync<ActorNoValido>(
            () => servicio.ResolverActorAsync("mcedeno", exigirIntegracion: true));

        Assert.Equal(_escenario.Integracion.Id, integracion.Id);
        Assert.Equal("La clave de API debe estar asociada a un usuario de tipo Integración.", error.Message);
    }

    [Fact]
    public async Task Lista_solo_los_usuarios_activos_por_nombre()
    {
        var usuarios = await _escenario.ServicioUsuarios.ListarAsync();

        Assert.Equal(["claude", "lparedes", "mcedeno"], usuarios.Select(u => u.Alias));
    }
}
