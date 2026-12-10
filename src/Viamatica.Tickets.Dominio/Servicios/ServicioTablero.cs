namespace Viamatica.Tickets.Dominio.Servicios;

public class ServicioTablero(
    IConsultaTickets consulta,
    IConsultaProyectos proyectos,
    IRepositorioUsuarios usuarios)
{
    /// <summary>Del filtro usa responsable, tipo, prioridad y etiqueta.</summary>
    public async Task<TableroDto> ObtenerAsync(string clave, FiltroTickets filtro, Actor actor)
    {
        filtro = filtro with { Responsable = actor.AliasDe(filtro.Responsable) };
        var proyecto = await proyectos.ProyectoAsync(clave);
        var criterios = (await Criterios.DesdeAsync(filtro, usuarios)) with { ProyectoId = proyecto.Id };
        var tickets = await consulta.ListarAsync(criterios);
        var personas = await usuarios.PorIdAsync();

        var columnas = proyecto.Estados.OrderBy(e => e.Orden).Select(estado => new ColumnaTablero(
            estado.Nombre,
            estado.Categoria,
            [.. tickets
                .Where(t => t.EstadoId == estado.Id)
                .OrderBy(t => t.Orden)
                .ThenBy(t => t.Numero)
                .Select(t => Proyecciones.Resumen(t, proyecto, personas))]));

        return new TableroDto(proyecto.Clave, [.. columnas]);
    }
}
