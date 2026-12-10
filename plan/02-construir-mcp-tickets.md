# Construir el servidor MCP de VIAMATICA Tickets

Encargo para Claude Code. Construye un servidor MCP que conecte a Claude con el sistema de tickets a través de su API. El servidor es un adaptador: no tiene reglas de negocio ni toca la base de datos.

## Antes de escribir código

1. Lee `CLAUDE.md`, `docs/api.md` (el contrato que vas a consumir) y la sección 3 de `docs/modelo-de-dominio.md` (las reglas que la API hace cumplir).
2. Comprueba que la API responde: `Invoke-RestMethod http://localhost:5180/` debe devolver una línea. Si no responde, pide que la levanten; no la arranques tú.
3. Presenta un plan con las tres fases de abajo y espera aprobación.

## Decisiones ya tomadas

- **Proyecto:** `src/Viamatica.Tickets.Mcp`, aplicación de consola en .NET 10, agregada a `Viamatica.Tickets.slnx`.
- **Transporte:** stdio. Claude Code arranca el servidor como un proceso local.
- **Paquetes:** `ModelContextProtocol` y `Microsoft.Extensions.Hosting`. Ningún otro.
- **Referencias:** solo `Viamatica.Tickets.Dominio`, para reutilizar los `record` de `Contratos.cs`. No referencia la Api ni la Web, y no usa los servicios del Dominio: todo pasa por HTTP.
- **Configuración por variables de entorno:**

  | Variable | Uso |
  |---|---|
  | `TICKETS_API_URL` | Base de la API. Por defecto `http://localhost:5180`. |
  | `TICKETS_TOKEN` | Token personal de quien usa el servidor. Obligatorio. |

- **Quién actúa:** el servidor envía `Authorization: Bearer <TICKETS_TOKEN>` en cada llamada. Todo lo que haga queda a nombre del dueño del token.
- **La salida estándar es el protocolo.** Nada escribe en ella salvo el SDK: los logs van a la salida de error.
- **El token es un secreto:** no se escribe en logs, en resultados de herramientas ni en archivos.

## Estructura

| Archivo o carpeta | Contenido |
|---|---|
| `Program.cs` | Solo compone: host, logs a la salida de error, `HttpClient`, servidor MCP por stdio y registro de herramientas, recursos y prompts. |
| `ClienteTickets.cs` | Único punto que habla con la API. Un método por llamada de `docs/api.md` que use el servidor. Convierte una respuesta de error en una excepción `ErrorTickets` con el `mensaje` de la API. |
| `Herramientas/` | Clases de herramientas. |
| `Recursos/` | Clases de recursos. |
| `Prompts/` | Clases de prompts. |
| `Formato.cs` | Convierte tickets y listas en texto Markdown corto. |
| `CLAUDE.md` | Las convenciones de este proyecto, en no más de 12 líneas. |

Reglas de diseño:

- Una herramienta recibe parámetros simples, llama a `ClienteTickets` y devuelve texto. No arma URLs ni cabeceras.
- Los resultados son texto pensado para un modelo: Markdown breve con lo necesario para decidir el siguiente paso, no el JSON completo. Una lista muestra clave, prioridad, tipo, estado y título por línea.
- Si la API responde con error, la herramienta devuelve un resultado de error con el mensaje de la API tal cual. Esos mensajes explican la regla rota y el modelo los usa para corregirse.
- Si falta `TICKETS_TOKEN` o la API responde 401, el mensaje dice cómo resolverlo: crear un token en Perfil → Tokens personales y guardarlo en la variable de entorno `TICKETS_TOKEN`. El servidor arranca igual aunque falte el token.
- Cada nombre, descripción y parámetro va en español. La descripción dice qué hace la herramienta y cuándo conviene usarla, porque con eso decide el modelo.

## Los tres componentes

### Herramientas: acciones que el modelo decide ejecutar

| Herramienta | Parámetros | Llamada | Solo lectura |
|---|---|---|---|
| `mis_tickets` | ninguno | `GET /yo/tickets` | Sí |
| `buscar_tickets` | `proyecto`, `texto`, `estado`, `prioridad`, `responsable`: todos opcionales | `GET /tickets` | Sí |
| `ver_ticket` | `clave` | `GET /tickets/{clave}` | Sí |
| `crear_ticket` | `proyecto`, `tipo`, `titulo`, `descripcion`; `prioridad` y `asignarmelo` opcionales | `POST /tickets` | No |
| `comentar_ticket` | `clave`, `texto` | `POST /tickets/{clave}/comentarios` | No |
| `tomar_ticket` | `clave` | `PUT /tickets/{clave}/responsable` con `yo` | No |
| `cambiar_estado` | `clave`, `estadoDestino`; `resolucion`, `commit` y `motivo` opcionales | `POST /tickets/{clave}/transiciones` | No |

- `ver_ticket` incluye la descripción completa, los últimos comentarios y las transiciones disponibles, con lo que exige cada una.
- `mis_tickets` respeta el orden que devuelve la API (prioridad y antigüedad) y, si no hay ninguno, lo dice.
- Marca como de solo lectura las tres primeras con la anotación que ofrece el SDK.

### Recursos: datos que la persona adjunta a la conversación

| URI | Contenido |
|---|---|
| `tickets://proyectos` | Los proyectos con su conteo por categoría. |
| `tickets://proyectos/{clave}/flujo` | Estados y transiciones del proyecto. Plantilla de recurso. |
| `tickets://ticket/{clave}` | El ticket completo en Markdown. Plantilla de recurso. |

### Prompts: plantillas que la persona invoca

| Prompt | Argumento | Qué pide |
|---|---|---|
| `atender_ticket` | `clave` | Leer el ticket, reproducir el problema, proponer un plan corto y esperar aprobación antes de cambiar código. Recuerda que el ticket se cierra con nota de resolución y commit, después de que pasen las pruebas. |
| `reportar_error` | `resumen` | Redactar un ticket de tipo Error con las secciones «Qué pasa», «Cómo verlo» y «Qué se espera», mostrarlo y crearlo solo tras la confirmación de la persona. |

## Fases

Cada fase termina con `dotnet build src/Viamatica.Tickets.Mcp` sin advertencias, un commit y un resumen corto. Compila solo este proyecto: la API está corriendo y no hay que detenerla.

### Fase 1 · Servidor mínimo con dos herramientas
- Proyecto, paquetes, referencia al Dominio y alta en la solución.
- `Program.cs`, `ClienteTickets` y las herramientas `mis_tickets` y `ver_ticket`.
- Publica en una carpeta fuera de git: `dotnet publish src/Viamatica.Tickets.Mcp -c Release -o publicado/mcp-tickets`, y agrega `publicado/` a `.gitignore`.
- Crea `.mcp.json` en la raíz, sin secretos y sin rutas de una máquina:

```json
{
  "mcpServers": {
    "tickets": {
      "type": "stdio",
      "command": "dotnet",
      "args": ["${TICKETS_MCP_DLL}"],
      "env": {
        "TICKETS_API_URL": "${TICKETS_API_URL:-http://localhost:5180}",
        "TICKETS_TOKEN": "${TICKETS_TOKEN}"
      }
    }
  }
}
```

- Comprueba que el servidor arranca y habla el protocolo: ejecútalo, envíale por la entrada estándar las solicitudes `initialize` y `tools/list`, y verifica que responde con las dos herramientas y que no sale nada más por la salida estándar.
- Detente aquí. La persona define `TICKETS_MCP_DLL`, reinicia Claude Code y prueba las dos herramientas antes de seguir.

### Fase 2 · El resto de las herramientas
- `buscar_tickets`, `crear_ticket`, `comentar_ticket`, `tomar_ticket` y `cambiar_estado`.
- Publica de nuevo en la misma carpeta. Si la publicación falla porque un archivo está en uso, el servidor está conectado a una sesión de Claude Code: pide a la persona que lo desactive con `/mcp` y publica otra vez. No cambies la carpeta de publicación.

### Fase 3 · Recursos y prompts
- Los tres recursos y los dos prompts.
- `src/Viamatica.Tickets.Mcp/CLAUDE.md` con las convenciones del proyecto.
- Una sección «Servidor MCP» en el README: variables, cómo publicar y cómo conectarlo desde otro repositorio.
- Publica de nuevo y revisa el cambio completo con el subagente `revisor-calidad`.

## Lo que no debes hacer

- No dupliques reglas de negocio: si algo no se puede, lo dice la API.
- No accedas a la base de datos ni referencies la Api.
- No guardes el token en `.mcp.json`, en `appsettings`, en el código ni en un log.
- No agregues herramientas para administrar usuarios, tokens o el flujo: quedan fuera a propósito.
- No uses transporte HTTP ni agregues autenticación propia al servidor.
