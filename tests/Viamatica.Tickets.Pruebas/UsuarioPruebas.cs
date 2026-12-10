namespace Viamatica.Tickets.Pruebas;

public class UsuarioPruebas
{
    [Theory]
    [InlineData("")]
    [InlineData("Ana")]
    [InlineData("ana perez")]
    public void Un_alias_va_en_minusculas_y_sin_espacios(string alias)
    {
        var error = Assert.Throws<ErrorDominio>(() => Usuario.Crear(alias, "Ana", "", false, true));

        Assert.Equal($"El alias «{alias}» debe tener de 1 a 50 caracteres, en minúsculas y sin espacios.", error.Message);
    }

    [Fact]
    public void Un_usuario_valido_se_crea()
    {
        var usuario = Usuario.Crear("ana", " Ana ", null, false, true);

        Assert.Equal(("ana", "Ana", ""), (usuario.Alias, usuario.Nombre, usuario.Correo));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("1234567")]
    public void R21_una_clave_tiene_al_menos_8_caracteres(string? clave)
    {
        var error = Assert.Throws<ErrorDominio>(() => Usuario.ValidarClave(clave));

        Assert.Equal("La clave debe tener al menos 8 caracteres.", error.Message);
    }

    [Fact]
    public void R21_una_clave_de_8_caracteres_vale()
    {
        Assert.Equal("12345678", Usuario.ValidarClave("12345678"));
    }

    [Fact]
    public void Solo_ingresa_un_usuario_activo_y_con_clave()
    {
        var usuario = Usuario.Crear("ana", "Ana", "", false, true);
        var sinClave = usuario.PuedeIngresar;

        usuario.AsignarClave("hash");
        var conClave = usuario.PuedeIngresar;
        usuario.Activo = false;

        Assert.Equal((false, true, false), (sinClave, conClave, usuario.PuedeIngresar));
    }
}
