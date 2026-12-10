using System.Security.Cryptography;
using System.Text;
using Viamatica.Tickets.Dominio.Errores;
using Viamatica.Tickets.Dominio.Servicios;

namespace Viamatica.Tickets.Api.Acceso;

/// <summary>Dice quién escribe, a partir de las cabeceras. Las claves no se registran ni se devuelven.</summary>
public class ResolvedorActor(ServicioUsuarios usuarios, IConfiguration configuracion)
{
    private const string CabeceraClave = "X-Api-Key";
    private const string CabeceraUsuario = "X-Usuario";

    public async Task<int> ResolverAsync(HttpRequest solicitud)
    {
        // Si llegan las dos cabeceras manda la clave, aunque no sirva.
        if (solicitud.Headers.TryGetValue(CabeceraClave, out var clave))
        {
            var alias = AliasDeClave(clave.ToString());
            return (await usuarios.ResolverActorAsync(alias, exigirIntegracion: true)).Id;
        }

        string? usuario = solicitud.Headers[CabeceraUsuario];
        if (!string.IsNullOrWhiteSpace(usuario) && !configuracion.GetValue<bool>("Acceso:PermitirCabeceraUsuario"))
        {
            throw new ActorNoValido("La cabecera X-Usuario está desactivada en esta instalación. Usa X-Api-Key.");
        }

        return (await usuarios.ResolverActorAsync(usuario)).Id;
    }

    private string AliasDeClave(string recibida)
    {
        var huella = Huella(recibida);
        string? alias = null;

        // Se recorren todas, para que el tiempo no diga cuál coincidió.
        foreach (var par in configuracion.GetSection("Integraciones:Claves").GetChildren())
        {
            if (!string.IsNullOrEmpty(par.Value)
                && CryptographicOperations.FixedTimeEquals(huella, Huella(par.Value)))
            {
                alias = par.Key;
            }
        }

        return alias ?? throw new ActorNoValido("La clave de API no es válida.");
    }

    private static byte[] Huella(string texto) => SHA256.HashData(Encoding.UTF8.GetBytes(texto));
}
