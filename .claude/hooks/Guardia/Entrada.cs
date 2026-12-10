using System.Text;
using System.Text.Json;

namespace Guardia;

/// <summary>Datos del evento que Claude Code entrega por stdin.</summary>
public record EntradaHook(string Herramienta, string Comando, string Cwd, string SesionId, string Origen)
{
    public static EntradaHook? Leer(Stream stdin)
    {
        try
        {
            using var lector = new StreamReader(stdin, new UTF8Encoding(false));
            using var documento = JsonDocument.Parse(lector.ReadToEnd());
            var raiz = documento.RootElement;
            var herramienta = raiz.TryGetProperty("tool_input", out var ti) ? ti : default;
            var cwd = Texto(raiz, "cwd");
            return new EntradaHook(
                Texto(raiz, "tool_name"),
                Texto(herramienta, "command"),
                cwd == "" ? Directory.GetCurrentDirectory() : cwd,
                Texto(raiz, "session_id"),
                Texto(raiz, "source"));
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static string Texto(JsonElement objeto, string nombre) =>
        objeto.ValueKind == JsonValueKind.Object
        && objeto.TryGetProperty(nombre, out var valor)
        && valor.ValueKind == JsonValueKind.String
            ? valor.GetString() ?? ""
            : "";
}

/// <summary>Respuesta de un hook PreToolUse (permissionDecision: deny, ask o allow).</summary>
public static class Salida
{
    public static void Decidir(string decision, string motivo)
    {
        var json = System.Text.Json.JsonSerializer.Serialize(new
        {
            hookSpecificOutput = new
            {
                hookEventName = "PreToolUse",
                permissionDecision = decision,
                permissionDecisionReason = motivo,
            },
        });
        using var salida = Console.OpenStandardOutput();
        salida.Write(new UTF8Encoding(false).GetBytes(json));
    }
}
