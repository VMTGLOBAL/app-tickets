namespace Viamatica.Tickets.Dominio.Puertos;

public interface IGeneradorTokens
{
    /// <summary>Un token aleatorio nuevo.</summary>
    string Generar();

    /// <summary>Lo que se guarda y se busca en lugar del token.</summary>
    string Hash(string token);
}
