namespace Viamatica.Tickets.Pruebas;

public class UsuarioPruebas
{
    [Theory]
    [InlineData("")]
    [InlineData("Ana")]
    [InlineData("ana perez")]
    public void Un_alias_va_en_minusculas_y_sin_espacios(string alias)
    {
        var error = Assert.Throws<ErrorDominio>(
            () => Usuario.Crear(alias, "Ana", "", TipoUsuario.Persona, true));

        Assert.Equal($"El alias «{alias}» debe tener de 1 a 50 caracteres, en minúsculas y sin espacios.", error.Message);
    }

    [Fact]
    public void Un_usuario_valido_se_crea()
    {
        var usuario = Usuario.Crear("ana", " Ana ", null, TipoUsuario.Persona, true);

        Assert.Equal(("ana", "Ana", ""), (usuario.Alias, usuario.Nombre, usuario.Correo));
    }
}
