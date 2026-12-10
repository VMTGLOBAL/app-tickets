namespace Viamatica.Tickets.Pruebas;

public class NormalizadorEtiquetasPruebas
{
    [Theory]
    [InlineData("API", "api")]
    [InlineData("  Base de   Datos ", "base-de-datos")]
    [InlineData("Documentación", "documentacion")]
    [InlineData("pingüino", "pinguino")]
    [InlineData("AÑO", "año")]
    [InlineData("   ", "")]
    [InlineData(null, "")]
    public void Normaliza_minusculas_sin_tildes_y_con_guiones(string? entrada, string esperada)
    {
        Assert.Equal(esperada, NormalizadorEtiquetas.Normalizar(entrada));
    }
}
