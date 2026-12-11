# Servidor MCP

- Adaptador por stdio sobre la API (`docs/api.md`): sin reglas de negocio, base de datos ni referencia a Api o Web.
- Del Dominio solo se usan los `record` y las enumeraciones de `Contratos.cs`.
- Solo `ClienteTickets` arma URLs y llama a la API; los fallos salen como `ErrorTickets` con el mensaje de la API.
- Una herramienta recibe parámetros simples y devuelve Markdown breve de `Formato.cs`, nunca el JSON.
- La salida estándar es el protocolo: nada de `Console.Write`; los logs van a la salida de error.
- `TICKETS_TOKEN` es secreto: ni en logs, ni en resultados, ni en archivos.
- Nombres, descripciones y parámetros en español; marca `ReadOnly` o `Destructive` según corresponda.
- Compila solo este proyecto. Publica en `publicado/mcp-tickets`; si está en uso, pide desactivarlo con `/mcp`.
