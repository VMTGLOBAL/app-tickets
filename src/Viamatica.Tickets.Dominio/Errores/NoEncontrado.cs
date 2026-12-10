namespace Viamatica.Tickets.Dominio.Errores;

/// <summary>Lo pedido no existe.</summary>
public class NoEncontrado(string mensaje) : Exception(mensaje);
