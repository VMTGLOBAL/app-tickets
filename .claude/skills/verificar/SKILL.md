---
name: verificar
description: Verifica con evidencia que un cambio de VIAMATICA Tickets está terminado - compila, corre las pruebas, revisa que no se debilitaron pruebas ni se colaron secretos o cambios no pedidos. Úsala al terminar una tarea que editó código y antes de cada commit.
allowed-tools: Bash(dotnet build *), Bash(dotnet test *), Bash(git diff *), Bash(git status *)
---

# Verificar un cambio

## Estado actual

!`git status --short`

## Archivos cambiados

!`git diff --stat HEAD`

## Procedimiento

Ejecuta cada compuerta y anota el resultado real; no la des por buena sin correrla.

1. **Compila:** `dotnet build`, sin advertencias nuevas. Si la API o la web están corriendo y Windows bloquea sus DLL, compila solo
   el proyecto afectado con `-o` hacia una carpeta temporal.
2. **Pruebas:** `dotnet test`. Copia la línea del resumen (aprobadas, fallidas, omitidas).
3. **Pruebas intactas:** `git diff HEAD -- tests/`. Busca `Skip`, pruebas borradas y aserciones que pasaron
   de comparar un valor concreto a algo genérico (`Assert.True(true)`, `Assert.NotNull` donde había `Assert.Equal`).
4. **Sin secretos:** `git diff HEAD` sin `Password=` con valor real, claves de API ni tokens.
5. **Alcance:** compara los archivos cambiados con lo que se pidió. Lista cualquier archivo que no tenga relación.

## Reporte

| Compuerta | Resultado | Evidencia |
|---|---|---|
| Compila | ✅ / ❌ | ... |
| Pruebas | ✅ / ❌ | resumen de `dotnet test` |
| Pruebas intactas | ✅ / ❌ | ... |
| Sin secretos | ✅ / ❌ | ... |
| Alcance | ✅ / ⚠️ | archivos fuera del pedido |

"Terminado" solo si todas las compuertas están en ✅. Si alguna falla, dilo primero y no propongas commit.
