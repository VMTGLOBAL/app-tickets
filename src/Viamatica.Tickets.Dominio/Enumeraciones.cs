namespace Viamatica.Tickets.Dominio;

public enum TipoToken
{
    Sesion,
    Personal,
}

public enum TipoTicket
{
    Error,
    Tarea,
    Historia,
    Mejora,
}

public enum Prioridad
{
    Baja,
    Media,
    Alta,
    Critica,
}

public enum CategoriaEstado
{
    PorHacer,
    EnCurso,
    Hecho,
}
