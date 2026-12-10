# VIAMATICA Tickets

Gestor de tickets inspirado en Jira, hecho con .NET 10: API con Minimal API y EF Core, y web con Blazor. Sirve como sistema de tickets de ejemplo para conectarlo con Claude por MCP.

Estado: el repositorio tiene la configuración de Claude Code, el modelo, el contrato de la API, las semillas y el plan de construcción. El código de la aplicación se construye siguiendo `plan/`.

## Qué hay en el repositorio

| Ruta | Contenido |
|---|---|
| `CLAUDE.md` y `src/*/CLAUDE.md` | Instrucciones para Claude Code: generales, del Dominio, de la API y de la web. |
| `.claude/rules/` | Reglas por ruta: backend y SOLID, base de datos, pruebas y estilos. |
| `.claude/hooks/` | Hooks guardianes que bloquean comandos destructivos y el push a `main`. |
| `.claude/agents/` y `.claude/skills/` | Subagente `revisor-calidad` y skill `/verificar`. |
| `docs/modelo-de-dominio.md` | Entidades, reglas de negocio y evaluación frente a Jira. |
| `docs/api.md` | Contrato HTTP y cómo se identifica quien actúa. |
| `data/` | Semillas: usuarios ficticios y un proyecto de ejemplo con 28 tickets. |
| `plan/` | Instrucciones de consola y encargo de construcción por fases. |
| `scripts/` | Script del esquema propio en PostgreSQL. |

## Cómo empezar

Sigue `plan/00-instrucciones-consola.md`.

## Arquitectura en una línea

Hexagonal: `Web → Dominio ← Api`. El Dominio define las reglas y los puertos; la API los implementa con EF Core y publica las rutas; la web habla con la API solo por HTTP.
