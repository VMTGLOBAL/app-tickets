namespace Viamatica.Tickets.Pruebas;

public class TokenAccesoPruebas
{
    private static TokenAcceso Sesion() =>
        TokenAcceso.DeSesion(1, "token-de-prueba", "hash", Escenario.Fecha);

    private static TokenAcceso Personal() =>
        TokenAcceso.Personal(1, "Mi agente", "token-de-prueba", "hash", Escenario.Fecha);

    [Fact]
    public void R19_un_token_personal_no_vence()
    {
        Assert.True(Personal().EstaVigente(Escenario.Fecha.AddYears(5)));
    }

    [Fact]
    public void R19_un_token_revocado_deja_de_estar_vigente()
    {
        var token = Personal();

        token.Revocar();

        Assert.False(token.EstaVigente(Escenario.Fecha));
    }

    [Fact]
    public void R22_una_sesion_dura_12_horas()
    {
        var token = Sesion();

        Assert.Equal(
            ("Sesión web", Escenario.Fecha.AddHours(12), true, false),
            (token.Nombre, token.ExpiraEl,
                token.EstaVigente(Escenario.Fecha.AddHours(11)), token.EstaVigente(Escenario.Fecha.AddHours(13))));
    }

    [Fact]
    public void El_uso_se_anota_la_primera_vez_y_luego_cada_5_minutos()
    {
        var token = Personal();

        var usos = new[]
        {
            token.RegistrarUso(Escenario.Fecha),
            token.RegistrarUso(Escenario.Fecha.AddMinutes(4)),
            token.RegistrarUso(Escenario.Fecha.AddMinutes(5)),
        };

        Assert.Equal([true, false, true], usos);
        Assert.Equal(Escenario.Fecha.AddMinutes(5), token.UltimoUsoEl);
    }
}
