namespace Viamatica.Tickets.Pruebas.Dobles;

/// <summary>Determinista y sin criptografía: solo para las pruebas del Dominio.</summary>
public class ProtectorClavesFalso : IProtectorClaves
{
    public int Verificaciones { get; private set; }

    public string Proteger(string clave) => $"falso:{clave}";

    public bool Verificar(string clave, string hash)
    {
        Verificaciones++;
        return hash == Proteger(clave);
    }
}
