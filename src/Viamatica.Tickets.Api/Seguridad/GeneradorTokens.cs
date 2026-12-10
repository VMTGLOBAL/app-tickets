using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;
using Viamatica.Tickets.Dominio.Puertos;

namespace Viamatica.Tickets.Api.Seguridad;

/// <summary>Tokens opacos de 32 bytes en Base64Url; se guarda su SHA-256 en hexadecimal.</summary>
public class GeneradorTokens : IGeneradorTokens
{
    private const int Bytes = 32;

    public string Generar() => Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(Bytes));

    public string Hash(string token) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}
