namespace Viamatica.Tickets.Pruebas;

public class ServicioFlujoPruebas
{
    private readonly Escenario _escenario = new();
    private ServicioFlujo Servicio => _escenario.ServicioFlujo;
    private Actor Admin => _escenario.ActorAdmin;

    [Fact]
    public async Task Agregar_un_estado_y_una_transicion_se_guarda_y_devuelve_el_flujo()
    {
        await Servicio.AgregarEstadoAsync("ABC", new AgregarEstadoSolicitud("Bloqueado", CategoriaEstado.EnCurso), Admin);

        var flujo = await Servicio.AgregarTransicionAsync(
            "ABC", new AgregarTransicionSolicitud("Bloquear", "En curso", "Bloqueado"), Admin);

        Assert.All(flujo.Estados, e => Assert.True(e.Id > 0));
        Assert.Equal(("Bloquear", "En curso", "Bloqueado"), Resumir(flujo.Transiciones[^1]));
        Assert.Equal(2, _escenario.Proyectos.Guardados);
    }

    [Fact]
    public async Task R5_no_se_elimina_un_estado_que_tiene_tickets()
    {
        _escenario.TicketEn("En curso");

        var error = await Assert.ThrowsAsync<ErrorDominio>(
            () => Servicio.EliminarEstadoAsync("ABC", _escenario.IdEstado("En curso"), Admin));

        Assert.Equal(
            "No se puede eliminar «En curso» porque tiene tickets. Muévelos a otro estado primero.",
            error.Message);
        Assert.Equal(0, _escenario.Proyectos.Guardados);
    }

    [Fact]
    public async Task R5_se_elimina_un_estado_sin_tickets()
    {
        _escenario.TicketEn("En curso");

        var flujo = await Servicio.EliminarEstadoAsync("ABC", _escenario.IdEstado("En revisión"), Admin);

        Assert.Equal(["Por hacer", "En curso", "Hecho"], flujo.Estados.Select(e => e.Nombre));
    }

    [Fact]
    public async Task Actualizar_un_estado_cambia_su_nombre()
    {
        var id = _escenario.IdEstado("En revisión");

        var flujo = await Servicio.ActualizarEstadoAsync(
            "ABC", id, new ActualizarEstadoSolicitud("Pruebas", CategoriaEstado.EnCurso, 3), Admin);

        Assert.Equal("Pruebas", flujo.Estados.Single(e => e.Id == id).Nombre);
    }

    [Fact]
    public async Task Eliminar_una_transicion_que_no_existe_no_se_encuentra()
    {
        var error = await Assert.ThrowsAsync<NoEncontrado>(() => Servicio.EliminarTransicionAsync("ABC", 999, Admin));

        Assert.Equal("No existe esa transición en el proyecto ABC.", error.Message);
    }

    [Fact]
    public async Task Eliminar_una_transicion_la_quita_del_flujo()
    {
        var iniciar = (await Servicio.ObtenerAsync("ABC")).Transiciones[0];

        var flujo = await Servicio.EliminarTransicionAsync("ABC", iniciar.Id, Admin);

        Assert.DoesNotContain(flujo.Transiciones, t => t.Id == iniciar.Id);
        Assert.Equal(6, flujo.Transiciones.Count);
    }

    [Fact]
    public async Task R26_un_miembro_no_edita_el_flujo()
    {
        var miembro = _escenario.ActorPersona;
        var estado = _escenario.IdEstado("En revisión");
        Func<Task>[] escrituras =
        [
            () => Servicio.AgregarEstadoAsync(
                "ABC", new AgregarEstadoSolicitud("Bloqueado", CategoriaEstado.EnCurso), miembro),
            () => Servicio.ActualizarEstadoAsync(
                "ABC", estado, new ActualizarEstadoSolicitud("Pruebas", CategoriaEstado.EnCurso, 3), miembro),
            () => Servicio.EliminarEstadoAsync("ABC", estado, miembro),
            () => Servicio.AgregarTransicionAsync(
                "ABC", new AgregarTransicionSolicitud("Saltar", "Por hacer", "Hecho"), miembro),
            () => Servicio.EliminarTransicionAsync("ABC", 999, miembro),
        ];

        foreach (var escritura in escrituras)
        {
            var error = await Assert.ThrowsAsync<NoAutorizado>(escritura);
            Assert.Equal("Solo un administrador puede hacer esto.", error.Message);
        }

        Assert.Equal(0, _escenario.Proyectos.Guardados);
    }

    private static (string, string, string) Resumir(TransicionDto t) => (t.Nombre, t.Origen, t.Destino);
}
