namespace Viamatica.Tickets.Dominio.Puertos;

public interface IRepositorioProyectos
{
    /// <summary>El proyecto con su flujo, listo para modificarlo y guardarlo.</summary>
    Task<Proyecto?> BuscarParaEditarAsync(string clave);

    /// <summary>Agrega el proyecto si es nuevo y guarda sus cambios.</summary>
    Task GuardarAsync(Proyecto proyecto);
}
