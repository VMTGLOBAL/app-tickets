using Microsoft.AspNetCore.Components;
using Viamatica.Tickets.Web.Servicios;

namespace Viamatica.Tickets.Web.Components;

/// <summary>Sesión, carga y errores de la API, para páginas y piezas que leen datos.</summary>
public abstract class PaginaBase : ComponentBase, IDisposable
{
    [Inject] protected ApiCliente Api { get; set; } = default!;
    [Inject] protected SesionActual Sesion { get; set; } = default!;
    [Inject] protected NavigationManager Navegacion { get; set; } = default!;

    protected string? Error { get; set; }
    protected bool Cargando { get; private set; } = true;
    protected bool EsAdministrador => Sesion.Usuario?.EsAdministrador == true;

    /// <summary>Se puede ver sin haber ingresado.</summary>
    protected virtual bool EsPublica => false;

    protected virtual Task CargarAsync() => Task.CompletedTask;

    protected override void OnInitialized() => Sesion.Cambio += AlCambiarSesion;

    protected override async Task OnParametersSetAsync()
    {
        Cargando = true;
        await Sesion.RestaurarAsync();
        if (!EsPublica && Sesion.Usuario is null)
        {
            IrAIngresar();
            return;
        }

        await Ejecutar(CargarAsync);
        Cargando = false;
    }

    protected async Task<bool> Ejecutar(Func<Task> accion)
    {
        Error = null;
        try
        {
            await accion();
            return true;
        }
        catch (ErrorApi error) when (error.SinSesion && !EsPublica)
        {
            await Sesion.CerrarAsync();
            IrAIngresar();
            return false;
        }
        catch (ErrorApi error)
        {
            Error = error.Message;
            return false;
        }
    }

    public void Dispose()
    {
        Sesion.Cambio -= AlCambiarSesion;
        GC.SuppressFinalize(this);
    }

    private void IrAIngresar()
    {
        var actual = "/" + Navegacion.ToBaseRelativePath(Navegacion.Uri);
        Navegacion.NavigateTo($"ingresar?volver={Uri.EscapeDataString(actual)}");
    }

    private void AlCambiarSesion() => _ = InvokeAsync(StateHasChanged);
}
