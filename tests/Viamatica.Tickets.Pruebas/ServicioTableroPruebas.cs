namespace Viamatica.Tickets.Pruebas;

public class ServicioTableroPruebas
{
    private readonly Escenario _escenario = new();
    private ServicioTablero Servicio => _escenario.ServicioTablero;

    [Fact]
    public async Task El_tablero_tiene_una_columna_por_estado_con_sus_tickets_en_orden()
    {
        _escenario.NuevoTicket().Orden = 2;
        _escenario.NuevoTicket().Orden = 1;
        _escenario.TicketEn("Hecho");

        var tablero = await Servicio.ObtenerAsync("ABC", new FiltroTickets(), _escenario.ActorPersona);

        Assert.Equal(["Por hacer", "En curso", "En revisión", "Hecho"], tablero.Columnas.Select(c => c.Estado));
        Assert.Equal(["ABC-2", "ABC-1"], tablero.Columnas[0].Tickets.Select(t => t.Clave));
        Assert.Empty(tablero.Columnas[1].Tickets);
        Assert.Equal("ABC-3", Assert.Single(tablero.Columnas[3].Tickets).Clave);
    }

    [Fact]
    public async Task El_tablero_filtra_por_responsable_tipo_y_prioridad()
    {
        _escenario.NuevoTicket();
        var asignado = _escenario.NuevoTicket();
        asignado.ResponsableId = _escenario.Persona.Id;

        var tablero = await Servicio.ObtenerAsync(
            "ABC",
            new FiltroTickets(Responsable: "mcedeno", Tipo: TipoTicket.Tarea, Prioridad: Prioridad.Media),
            _escenario.ActorPersona);

        Assert.Equal(asignado.Clave, Assert.Single(tablero.Columnas.SelectMany(c => c.Tickets)).Clave);
    }
}
