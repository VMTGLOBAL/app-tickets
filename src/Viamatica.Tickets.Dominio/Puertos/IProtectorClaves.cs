namespace Viamatica.Tickets.Dominio.Puertos;

/// <summary>Cómo se guarda una clave. El algoritmo es infraestructura.</summary>
public interface IProtectorClaves
{
    string Proteger(string clave);

    /// <summary>
    /// Con un hash vacío hace el mismo trabajo y devuelve falso, para que el tiempo de respuesta
    /// no revele qué alias existen.
    /// </summary>
    bool Verificar(string clave, string hash);
}
