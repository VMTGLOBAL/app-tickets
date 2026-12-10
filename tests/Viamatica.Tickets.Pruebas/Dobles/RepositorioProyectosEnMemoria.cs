namespace Viamatica.Tickets.Pruebas.Dobles;

public class RepositorioProyectosEnMemoria(RepositorioTicketsEnMemoria tickets)
    : IConsultaProyectos, IRepositorioProyectos
{
    private int _ultimoId;

    public List<Proyecto> Proyectos { get; } = [];

    public int Guardados { get; private set; }

    public Task<IReadOnlyList<Proyecto>> ListarAsync() => Task.FromResult<IReadOnlyList<Proyecto>>(Proyectos);

    public Task<Proyecto?> LeerPorClaveAsync(string clave) => PorClaveAsync(clave);

    public Task<Proyecto?> BuscarParaEditarAsync(string clave) => PorClaveAsync(clave);

    public Task<Proyecto?> LeerPorIdAsync(int id) => Task.FromResult(Proyectos.FirstOrDefault(p => p.Id == id));

    public Task<IReadOnlyList<ConteoEstado>> ContarTicketsPorEstadoAsync() =>
        Task.FromResult<IReadOnlyList<ConteoEstado>>(tickets.Tickets
            .GroupBy(t => t.EstadoId)
            .Select(g => new ConteoEstado(g.Key, g.Count()))
            .ToList());

    public Task GuardarAsync(Proyecto proyecto)
    {
        Agregar(proyecto);
        Guardados++;
        return Task.CompletedTask;
    }

    /// <summary>Asigna los Ids que faltan, como lo haría la base de datos.</summary>
    public Proyecto Agregar(Proyecto proyecto)
    {
        if (!Proyectos.Contains(proyecto))
        {
            proyecto.Id = ++_ultimoId;
            Proyectos.Add(proyecto);
        }

        foreach (var estado in proyecto.Estados.Where(e => e.Id == 0))
        {
            estado.Id = ++_ultimoId;
            estado.ProyectoId = proyecto.Id;
        }

        foreach (var transicion in proyecto.Transiciones.Where(t => t.Id == 0))
        {
            transicion.Id = ++_ultimoId;
            transicion.ProyectoId = proyecto.Id;
            transicion.EstadoOrigenId = transicion.EstadoOrigen!.Id;
            transicion.EstadoDestinoId = transicion.EstadoDestino!.Id;
        }

        return proyecto;
    }

    private Task<Proyecto?> PorClaveAsync(string clave) =>
        Task.FromResult(Proyectos.FirstOrDefault(p => p.Clave == clave));
}
