namespace Viamatica.Tickets.Dominio.Servicios;

public class ServicioProyectos(
    IConsultaProyectos consulta,
    IRepositorioProyectos repositorio,
    IRepositorioUsuarios usuarios)
{
    public async Task<ProyectoDto> CrearAsync(CrearProyectoSolicitud solicitud, Actor actor)
    {
        actor.ExigirAdministrador();
        var lider = await usuarios.UsuarioAsync(solicitud.Lider ?? "");
        var proyecto = Proyecto.Crear(solicitud.Clave, solicitud.Nombre, solicitud.Descripcion, lider);
        if (await consulta.LeerPorClaveAsync(proyecto.Clave) is not null)
        {
            throw new ErrorDominio($"Ya existe un proyecto con la clave «{proyecto.Clave}». Usa otra clave.");
        }

        await repositorio.GuardarAsync(proyecto);
        return await ADtoAsync(proyecto);
    }

    public async Task<IReadOnlyList<ProyectoResumen>> ListarAsync()
    {
        var proyectos = await consulta.ListarAsync();
        var personas = await usuarios.PorIdAsync();
        var totales = (await consulta.ContarTicketsPorEstadoAsync()).ToDictionary(c => c.EstadoId, c => c.Total);

        return [.. proyectos.OrderBy(p => p.Clave).Select(p => new ProyectoResumen(
            p.Clave,
            p.Nombre,
            p.Descripcion,
            Proyecciones.Persona(personas, p.LiderId),
            p.Archivado,
            Contar(p, totales)))];
    }

    public async Task<ProyectoDto> ObtenerAsync(string clave) =>
        await ADtoAsync(await consulta.ProyectoAsync(clave));

    public async Task<ProyectoDto> ArchivarAsync(string clave, Actor actor)
    {
        actor.ExigirAdministrador();
        var proyecto = await repositorio.ProyectoParaEditarAsync(clave);
        proyecto.Archivar();
        await repositorio.GuardarAsync(proyecto);
        return await ADtoAsync(proyecto);
    }

    private async Task<ProyectoDto> ADtoAsync(Proyecto proyecto)
    {
        var lider = Proyecciones.Persona(await usuarios.PorIdAsync(), proyecto.LiderId);
        return new ProyectoDto(proyecto.Clave, proyecto.Nombre, proyecto.Descripcion, lider, proyecto.Archivado);
    }

    private static ConteoCategorias Contar(Proyecto proyecto, IReadOnlyDictionary<int, int> totales)
    {
        int De(CategoriaEstado categoria) => proyecto.Estados
            .Where(e => e.Categoria == categoria)
            .Sum(e => totales.GetValueOrDefault(e.Id));

        return new ConteoCategorias(
            De(CategoriaEstado.PorHacer), De(CategoriaEstado.EnCurso), De(CategoriaEstado.Hecho));
    }
}
