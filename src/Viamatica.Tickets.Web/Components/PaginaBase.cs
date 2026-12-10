using Microsoft.AspNetCore.Components;
using Viamatica.Tickets.Web.Servicios;

namespace Viamatica.Tickets.Web.Components;

/// <summary>Carga, errores de la API y aviso de cambio de usuario, para páginas y piezas que leen datos.</summary>
public abstract class PaginaBase : ComponentBase, IDisposable
{
    [Inject] protected ApiCliente Api { get; set; } = default!;
    [Inject] protected SesionActual Sesion { get; set; } = default!;

    protected string? Error { get; set; }
    protected bool Cargando { get; private set; } = true;
    protected bool PuedeEscribir => Sesion.Alias is not null;

    protected virtual Task CargarAsync() => Task.CompletedTask;

    protected override void OnInitialized() => Sesion.Cambio += AlCambiarSesion;

    protected override async Task OnParametersSetAsync()
    {
        Cargando = true;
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

    private void AlCambiarSesion() => _ = InvokeAsync(StateHasChanged);
}
