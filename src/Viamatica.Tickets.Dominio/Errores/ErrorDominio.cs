namespace Viamatica.Tickets.Dominio.Errores;

/// <summary>Una regla de negocio rota. El mensaje se muestra tal cual a quien actúa.</summary>
public class ErrorDominio(string mensaje) : Exception(mensaje);
