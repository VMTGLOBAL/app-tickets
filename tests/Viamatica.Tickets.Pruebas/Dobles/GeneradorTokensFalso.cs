namespace Viamatica.Tickets.Pruebas.Dobles;

public class GeneradorTokensFalso : IGeneradorTokens
{
    private int _contador;

    public string Generar() => $"token-de-prueba-{++_contador}";

    public string Hash(string token) => $"hash:{token}";
}
