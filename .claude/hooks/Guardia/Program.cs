using Guardia;

// Uso: dotnet run --project .claude/hooks/Guardia -- <modo>   (el evento llega por stdin como JSON)
//   bloquear           PreToolUse: niega comandos peligrosos aunque vengan envueltos.
//   confirmar-borrado  PreToolUse: pide confirmación al borrar archivos versionados o anteriores a la sesión.
//   inicio-sesion      SessionStart: escribe la marca con la hora de inicio de la sesión.
Console.OutputEncoding = new System.Text.UTF8Encoding(false);
var modo = args.FirstOrDefault() ?? "";
var entrada = EntradaHook.Leer(Console.OpenStandardInput());

if (entrada is null)
{
    // Falla abierto: una entrada ilegible no debe dejar la sesión sin poder ejecutar nada.
    Console.Error.WriteLine("Guardia: la entrada del hook no es un JSON válido; no se evaluó el comando.");
    return 0;
}

switch (modo)
{
    case "bloquear" when entrada.Comando != "":
        if (BloquearComandos.Motivo(entrada) is { } bloqueo) Salida.Decidir("deny", bloqueo);
        break;
    case "confirmar-borrado" when entrada.Comando != "":
        if (ConfirmarBorrado.Motivo(entrada) is { } pregunta) Salida.Decidir("ask", pregunta);
        break;
    case "inicio-sesion":
        MarcaSesion.Escribir(entrada.SesionId);
        break;
    case "bloquear" or "confirmar-borrado":
        break;
    default:
        Console.Error.WriteLine($"Guardia: modo desconocido «{modo}». Modos válidos: bloquear, confirmar-borrado, inicio-sesion.");
        return 1;
}

return 0;
