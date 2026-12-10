#!/usr/bin/env bash
# Ejecuta el hook compilado de .claude/hooks/Guardia (arranca en ~0,1 s; `dotnet run` tardaría ~3,7 s por comando).
# Compila si falta la DLL o si algún .cs/.csproj es más reciente. Uso: guardia.sh <bloquear|confirmar-borrado|inicio-sesion>
dir="${CLAUDE_PROJECT_DIR:-.}/.claude/hooks/Guardia"
dll="$dir/bin/Release/net10.0/Guardia.dll"
bloqueo="${TMPDIR:-/tmp}/guardia-compilacion.lock"

desactualizado() {
  [ ! -f "$dll" ] || [ -n "$(find "$dir" -maxdepth 1 \( -name '*.cs' -o -name '*.csproj' \) -newer "$dll" -print -quit)" ]
}

if desactualizado; then
  # Los hooks de un mismo evento corren en paralelo: solo uno compila y los demás esperan su turno.
  adquirido=0
  for _ in $(seq 1 240); do
    if mkdir "$bloqueo" 2>/dev/null; then adquirido=1; break; fi
    sleep 0.5
  done
  # Falla cerrado: el código 2 bloquea la herramienta en PreToolUse (stderr llega a Claude).
  [ "$adquirido" = 1 ] || { rmdir "$bloqueo" 2>/dev/null; echo "Guardia: la compilación anterior no terminó; reintenta." >&2; exit 2; }
  if desactualizado; then
    dotnet build "$dir" -c Release -v q --nologo >&2 || { rmdir "$bloqueo"; echo "Guardia: no compila; revisa .claude/hooks/Guardia" >&2; exit 2; }
  fi
  rmdir "$bloqueo"
fi

exec dotnet "$dll" "$@"
