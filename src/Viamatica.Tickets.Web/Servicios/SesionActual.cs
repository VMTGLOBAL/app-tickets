using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.AspNetCore.Components.Server.ProtectedBrowserStorage;
using Viamatica.Tickets.Dominio;

namespace Viamatica.Tickets.Web.Servicios;

/// <summary>
/// Quién ingresó. Vive en el circuito y se guarda cifrada en el navegador, para que recargar
/// la página no obligue a ingresar de nuevo.
/// </summary>
public class SesionActual(ProtectedLocalStorage almacen)
{
    private const string Llave = "viamatica.sesion";
    private IngresoDto? ingreso;
    private Task? restauracion;

    public string? Token => Vigente?.Token;
    public UsuarioSesion? Usuario => Vigente?.Usuario;

    public event Action? Cambio;

    private IngresoDto? Vigente => ingreso is { } actual && actual.ExpiraEl > DateTime.UtcNow ? actual : null;

    /// <summary>Lee lo guardado en el navegador una sola vez por circuito.</summary>
    public Task RestaurarAsync() => restauracion ??= LeerAsync();

    public async Task IniciarAsync(IngresoDto nuevo)
    {
        (ingreso, restauracion) = (nuevo, Task.CompletedTask);
        await almacen.SetAsync(Llave, nuevo);
        Cambio?.Invoke();
    }

    public async Task CerrarAsync()
    {
        ingreso = null;
        await almacen.DeleteAsync(Llave);
        Cambio?.Invoke();
    }

    private async Task LeerAsync()
    {
        try
        {
            var guardado = await almacen.GetAsync<IngresoDto>(Llave);
            ingreso = guardado.Success ? guardado.Value : null;
        }
        // Cifrado con otras llaves o con otro formato: se descarta y se vuelve a ingresar.
        catch (Exception causa) when (causa is CryptographicException or JsonException)
        {
            await almacen.DeleteAsync(Llave);
        }

        Cambio?.Invoke();
    }
}
