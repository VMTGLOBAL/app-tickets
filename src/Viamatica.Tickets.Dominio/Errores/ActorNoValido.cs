namespace Viamatica.Tickets.Dominio.Errores;

/// <summary>Una escritura sin un usuario activo que la respalde (reglas R19 y R20).</summary>
public class ActorNoValido(string mensaje) : Exception(mensaje);
