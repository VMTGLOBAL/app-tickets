namespace Viamatica.Tickets.Dominio.Errores;

/// <summary>Otra escritura tomó el número de ticket mientras se creaba este. Se puede reintentar.</summary>
public class ConflictoDeNumero() : Exception("El número de ticket ya fue tomado.");
