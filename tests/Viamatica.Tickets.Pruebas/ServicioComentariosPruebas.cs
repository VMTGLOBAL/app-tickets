namespace Viamatica.Tickets.Pruebas;

public class ServicioComentariosPruebas
{
    private readonly Escenario _escenario = new();
    private ServicioComentarios Servicio => _escenario.ServicioComentarios;

    [Fact]
    public async Task Comentar_guarda_el_comentario_con_su_autor()
    {
        var ticket = _escenario.NuevoTicket();

        var detalle = await Servicio.ComentarAsync(
            ticket.Clave, new ComentarioSolicitud(" Lo reviso hoy. "), _escenario.ActorAdmin, Escenario.Fecha);

        var comentario = Assert.Single(detalle.Comentarios);
        Assert.Equal(("admin", "Lo reviso hoy."), (comentario.Autor.Alias, comentario.Texto));
        Assert.Equal(1, _escenario.Tickets.Guardados);
    }

    [Fact]
    public async Task Comentar_un_ticket_que_cambio_entretanto_lo_vuelve_a_leer_y_guarda_una_sola_vez()
    {
        var ticket = _escenario.NuevoTicket();
        _escenario.Tickets.ConflictosAlGuardar = 2;

        var detalle = await Servicio.ComentarAsync(
            ticket.Clave, new ComentarioSolicitud("Lo reviso hoy."), _escenario.ActorPersona, Escenario.Fecha);

        Assert.Single(detalle.Comentarios);
        Assert.Equal(1, _escenario.Tickets.Guardados);
    }

    [Fact]
    public async Task Comentar_un_ticket_que_no_deja_de_cambiar_avisa_que_cambio()
    {
        var ticket = _escenario.NuevoTicket();
        _escenario.Tickets.ConflictosAlGuardar = 10;

        var error = await Assert.ThrowsAsync<ConflictoDeEdicion>(() => Servicio.ComentarAsync(
            ticket.Clave, new ComentarioSolicitud("Hola"), _escenario.ActorPersona, Escenario.Fecha));

        Assert.Equal(
            $"El ticket {ticket.Clave} cambió mientras se guardaba. Vuelve a cargarlo e inténtalo de nuevo.",
            error.Message);
        Assert.Equal(0, _escenario.Tickets.Guardados);
    }

    [Fact]
    public async Task R24_el_comentario_guarda_la_via_del_token()
    {
        var ticket = _escenario.NuevoTicket();
        var agente = Escenario.ActorDe(_escenario.Persona, "Prueba MCP");

        var detalle = await Servicio.ComentarAsync(
            ticket.Clave, new ComentarioSolicitud("Hecho por el agente."), agente, Escenario.Fecha);

        var comentario = Assert.Single(detalle.Comentarios);
        Assert.Equal(("mcedeno", "Prueba MCP"), (comentario.Autor.Alias, comentario.Via));
    }

    [Fact]
    public async Task Comentar_un_ticket_inexistente_no_se_encuentra()
    {
        var error = await Assert.ThrowsAsync<NoEncontrado>(() => Servicio.ComentarAsync(
            "ABC-99", new ComentarioSolicitud("Hola"), _escenario.ActorPersona, Escenario.Fecha));

        Assert.Equal("No existe el ticket ABC-99.", error.Message);
    }
}
