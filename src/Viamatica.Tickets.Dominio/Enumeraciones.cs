namespace Viamatica.Tickets.Dominio;

public enum TipoUsuario
{
    Persona,
    Integracion,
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
