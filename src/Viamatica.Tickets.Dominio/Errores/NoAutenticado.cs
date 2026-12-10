namespace Viamatica.Tickets.Dominio.Errores;

/// <summary>No hay un token válido detrás de la llamada, o el alias y la clave no coinciden (R19 y R20).</summary>
public class NoAutenticado(string mensaje) : Exception(mensaje);
