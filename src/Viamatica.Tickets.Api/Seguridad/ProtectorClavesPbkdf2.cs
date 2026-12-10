using System.Security.Cryptography;
using Viamatica.Tickets.Dominio.Puertos;

namespace Viamatica.Tickets.Api.Seguridad;

/// <summary>PBKDF2-SHA256 con sal propia: <c>pbkdf2-sha256$600000$sal$hash</c>, en Base64.</summary>
public class ProtectorClavesPbkdf2 : IProtectorClaves
{
    private const string Algoritmo = "pbkdf2-sha256";
    private const int Iteraciones = 600_000;
    private const int BytesSal = 16;
    private const int BytesHash = 32;

    public string Proteger(string clave)
    {
        var sal = RandomNumberGenerator.GetBytes(BytesSal);
        var hash = Derivar(clave, sal, Iteraciones);
        return $"{Algoritmo}${Iteraciones}${Convert.ToBase64String(sal)}${Convert.ToBase64String(hash)}";
    }

    public bool Verificar(string clave, string hash)
    {
        if (hash.Split('$') is not [Algoritmo, var vueltas, var sal, var esperado]
            || !int.TryParse(vueltas, out var iteraciones))
        {
            // Cálculo de descarte: cuesta lo mismo que verificar a un alias que sí existe.
            Derivar(clave, new byte[BytesSal], Iteraciones);
            return false;
        }

        var calculado = Derivar(clave, Convert.FromBase64String(sal), iteraciones);
        return CryptographicOperations.FixedTimeEquals(calculado, Convert.FromBase64String(esperado));
    }

    private static byte[] Derivar(string clave, byte[] sal, int iteraciones) =>
        Rfc2898DeriveBytes.Pbkdf2(clave, sal, iteraciones, HashAlgorithmName.SHA256, BytesHash);
}
