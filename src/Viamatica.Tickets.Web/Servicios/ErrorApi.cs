using System.Net;

namespace Viamatica.Tickets.Web.Servicios;

/// <summary>La API rechazó la solicitud o no se pudo hablar con ella. El mensaje se muestra tal cual.</summary>
public class ErrorApi(string mensaje, Exception? causa = null, HttpStatusCode? codigo = null)
    : Exception(mensaje, causa)
{
    /// <summary>El token no sirve: hay que volver a ingresar.</summary>
    public bool SinSesion => codigo == HttpStatusCode.Unauthorized;
}
