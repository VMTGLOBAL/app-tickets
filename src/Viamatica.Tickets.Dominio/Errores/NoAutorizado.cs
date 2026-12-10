namespace Viamatica.Tickets.Dominio.Errores;

/// <summary>El token es válido pero la acción es solo para administradores (R26).</summary>
public class NoAutorizado(string mensaje) : Exception(mensaje);
