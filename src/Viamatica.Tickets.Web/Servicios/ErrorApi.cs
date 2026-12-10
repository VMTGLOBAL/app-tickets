namespace Viamatica.Tickets.Web.Servicios;

/// <summary>La API rechazó la solicitud o no se pudo hablar con ella. El mensaje se muestra tal cual.</summary>
public class ErrorApi(string mensaje, Exception? causa = null) : Exception(mensaje, causa);
