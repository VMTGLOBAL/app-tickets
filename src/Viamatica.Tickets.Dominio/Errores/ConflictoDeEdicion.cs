namespace Viamatica.Tickets.Dominio.Errores;

/// <summary>El ticket cambió entre que se leyó y se quiso guardar: no se guarda nada.</summary>
public class ConflictoDeEdicion(string clave)
    : ErrorDominio($"El ticket {clave} cambió mientras se guardaba. Vuelve a cargarlo e inténtalo de nuevo.");
