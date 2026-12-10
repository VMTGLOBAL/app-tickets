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
            ticket.Clave, new ComentarioSolicitud(" Lo reviso hoy. "), _escenario.Integracion.Id, Escenario.Fecha);

        var comentario = Assert.Single(detalle.Comentarios);
        Assert.Equal(("claude", "Lo reviso hoy."), (comentario.Autor.Alias, comentario.Texto));
        Assert.Equal(1, _escenario.Tickets.Guardados);
    }

    [Fact]
    public async Task Comentar_un_ticket_inexistente_no_se_encuentra()
    {
        var error = await Assert.ThrowsAsync<NoEncontrado>(() => Servicio.ComentarAsync(
            "ABC-99", new ComentarioSolicitud("Hola"), _escenario.Persona.Id, Escenario.Fecha));

        Assert.Equal("No existe el ticket ABC-99.", error.Message);
    }
}
