namespace Viamatica.Tickets.Pruebas;

public class ServicioTransicionesPruebas
{
    private readonly Escenario _escenario = new();
    private ServicioTransiciones Servicio => _escenario.ServicioTransiciones;
    private Actor Actor => _escenario.ActorPersona;

    [Fact]
    public async Task R24_el_historial_guarda_quien_movio_el_ticket_y_por_que_via()
    {
        var ticket = _escenario.NuevoTicket();
        var agente = Escenario.ActorDe(_escenario.Persona, "MCP en Claude Code");

        var detalle = await Servicio.EjecutarAsync(
            ticket.Clave, new TransicionSolicitud("En curso"), agente, Escenario.Fecha);

        var cambio = Assert.Single(detalle.Historial);
        Assert.Equal(("mcedeno", "MCP en Claude Code"), (cambio.Autor.Alias, cambio.Via));
    }

    [Fact]
    public async Task Mover_un_ticket_que_cambio_entretanto_no_se_reintenta()
    {
        var ticket = _escenario.NuevoTicket();
        _escenario.Tickets.ConflictosAlGuardar = 1;

        var error = await Assert.ThrowsAsync<ConflictoDeEdicion>(() => Servicio.EjecutarAsync(
            ticket.Clave, new TransicionSolicitud("En curso"), Actor, Escenario.Fecha));

        Assert.Equal(
            $"El ticket {ticket.Clave} cambió mientras se guardaba. Vuelve a cargarlo e inténtalo de nuevo.",
            error.Message);
        Assert.Equal(0, _escenario.Tickets.Guardados);
    }

    [Fact]
    public async Task Las_disponibles_dicen_que_hay_que_pedir()
    {
        var enCurso = _escenario.TicketEn("En curso");
        var hecho = _escenario.TicketEn("Hecho");

        var desdeEnCurso = await Servicio.ListarDisponiblesAsync(enCurso.Clave);
        var desdeHecho = await Servicio.ListarDisponiblesAsync(hecho.Clave);

        Assert.Equal(
            [
                new TransicionDisponible("Detener", "Por hacer", CategoriaEstado.PorHacer, false, false),
                new TransicionDisponible("Enviar a revisión", "En revisión", CategoriaEstado.EnCurso, false, false),
                new TransicionDisponible("Resolver", "Hecho", CategoriaEstado.Hecho, true, false),
            ],
            desdeEnCurso);
        Assert.Equal(
            new TransicionDisponible("Reabrir", "Por hacer", CategoriaEstado.PorHacer, false, true),
            Assert.Single(desdeHecho));
    }

    [Fact]
    public async Task En_un_proyecto_archivado_no_hay_transiciones_disponibles()
    {
        var ticket = _escenario.NuevoTicket();
        _escenario.Proyecto.Archivar();

        Assert.Empty(await Servicio.ListarDisponiblesAsync(ticket.Clave));
    }

    [Fact]
    public async Task R18_al_cambiar_de_estado_queda_al_final_de_la_columna_destino()
    {
        var primero = _escenario.TicketEn("En curso");
        primero.Orden = 5;
        var segundo = _escenario.NuevoTicket();

        var detalle = await Servicio.EjecutarAsync(
            segundo.Clave, new TransicionSolicitud("En curso"), Actor, Escenario.Fecha);

        Assert.Equal(6, detalle.Orden);
        Assert.Equal(1, _escenario.Tickets.Guardados);
    }

    [Fact]
    public async Task Resolver_deja_el_detalle_resuelto()
    {
        var ticket = _escenario.TicketEn("En curso");

        var detalle = await Servicio.EjecutarAsync(
            ticket.Clave,
            new TransicionSolicitud("Hecho", "Se corrigió el redondeo.", "d55cf4e"),
            Actor,
            Escenario.Fecha);

        Assert.Equal(("Hecho", "d55cf4e", (DateTime?)Escenario.Fecha), (detalle.Estado, detalle.CommitSolucion, detalle.ResueltoEl));
        Assert.Equal("Reabrir", Assert.Single(detalle.TransicionesDisponibles).Nombre);
    }

    [Fact]
    public async Task Un_estado_de_destino_que_no_existe_no_se_encuentra()
    {
        var ticket = _escenario.NuevoTicket();

        var error = await Assert.ThrowsAsync<NoEncontrado>(() => Servicio.EjecutarAsync(
            ticket.Clave, new TransicionSolicitud("Perdido"), Actor, Escenario.Fecha));

        Assert.Equal("No existe el estado «Perdido» en el proyecto ABC.", error.Message);
        Assert.Equal(0, _escenario.Tickets.Guardados);
    }
}
