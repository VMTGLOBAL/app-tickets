using System.Reflection;

namespace Viamatica.Tickets.Pruebas;

public class ArquitecturaPruebas
{
    private static readonly Assembly Dominio = Assembly.Load("Viamatica.Tickets.Dominio");

    [Theory]
    [InlineData("Microsoft.EntityFrameworkCore")]
    [InlineData("Microsoft.AspNetCore")]
    [InlineData("System.Net.Http")]
    public void El_dominio_no_referencia_infraestructura(string prefijo)
    {
        var referencias = Dominio.GetReferencedAssemblies().Select(a => a.Name ?? "");

        Assert.DoesNotContain(referencias, nombre => nombre.StartsWith(prefijo, StringComparison.Ordinal));
    }
}
