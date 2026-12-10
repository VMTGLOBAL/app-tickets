# Cómo construir la app desde la consola

Pasos para la persona que conduce la construcción con Claude Code. Todo en PowerShell.

## Requisitos

- SDK de .NET 10 (`dotnet --version`).
- Git y Git Bash: los hooks de `.claude/hooks` se ejecutan con `bash`.
- Claude Code con la sesión iniciada con la suscripción.
- Acceso a NuGet para restaurar paquetes.

## 1. Preparar el repositorio

```powershell
git clone https://github.com/VMTGLOBAL/app-tickets.git
cd app-tickets
git switch -c construccion-inicial
```

Copia dentro de la carpeta el contenido del kit (este archivo viene en él) y haz el primer commit:

```powershell
git add .
git commit -m "Kit inicial: configuración de Claude Code, modelo, contrato de la API, semillas y plan"
```

El hook Guardia bloquea el push a `main`, así que todo el trabajo va en la rama `construccion-inicial` y entra por pull request.

## 2. Abrir Claude Code y pedir el plan

```powershell
claude
```

La primera vez, el hook de inicio de sesión compila el proyecto Guardia y tarda unos segundos.

Dentro de la sesión:

1. `/model opusplan`
2. Activa Plan Mode.
3. Pega este pedido:

```text
Lee plan/01-construir-app-tickets.md y sigue sus instrucciones. Empieza por la sección «Antes de escribir código» y preséntame el plan por fases. No escribas código hasta que lo apruebe.
```

Revisa el plan. Si respeta los documentos, apruébalo.

## 3. Construir por fases

Claude Code se detiene al terminar cada fase. En cada parada:

- Lee el resumen y el resultado de `/verificar`.
- Revisa el diff de lo que más importa en esa fase (tabla de abajo).
- Si la conversación ya está larga, usa `/clear` y continúa con: `Continúa con la fase N de plan/01-construir-app-tickets.md. Las fases anteriores ya están en commits de esta rama.`

| Fase | Qué revisar |
|---|---|
| 1 · Esqueleto | Que el csproj del Dominio no tenga paquetes y que Web y Api no se referencien. |
| 2 · Dominio | Que cada regla R1 a R27 tenga prueba y que los mensajes de error se entiendan. |
| 3 · API | Las respuestas del recorrido con `Invoke-RestMethod`: el 401 sin token, el 400 de la regla R12 y la vía en el historial. Que ningún token ni clave aparezca en el resumen. |
| 4 · Web | La lista de comprobación manual, en el navegador. |
| 5 · Cierre | Los hallazgos del subagente `revisor-calidad` y el README. |

## 4. Probar en el navegador (después de la fase 4)

En dos terminales:

```powershell
dotnet run --project src/Viamatica.Tickets.Api
dotnet run --project src/Viamatica.Tickets.Web
```

Antes de arrancar, prepara un usuario para ingresar: copia `data/privado.ejemplo/` como `data/privado/` y cambia la clave inicial.

Abre http://localhost:5190 y comprueba:

- Sin ingresar, cualquier página lleva a «Ingresar». Con una clave equivocada sale «Alias o clave incorrectos.»
- Al ingresar llegas a «Mis tickets». Recargar la página conserva la sesión.
- En Proyectos aparece el proyecto de ejemplo con 28 tickets: 8 en Hecho, 2 en curso y 18 por hacer.
- Asígnate un ticket desde su detalle: aparece en «Mis tickets».
- Mueve un ticket de «Por hacer» a «En curso» arrastrando, y otro con el menú de la tarjeta.
- Pasar un ticket a «Hecho» pide la nota de resolución; sin ella, se ve el mensaje de la regla.
- El detalle del ticket muestra el historial con quién, cuándo y por qué vía.
- Crear un ticket nuevo con «Asignármelo»: recibe la siguiente clave del proyecto.
- En Perfil, crear un token personal: se muestra una sola vez. Revocarlo lo quita de la lista.
- Como administrador: crear un usuario en Usuarios e ingresar con él. Ese usuario no ve Usuarios ni puede editar el flujo.
- A 360 px de ancho, las columnas del tablero quedan una debajo de otra.

## 5. Conectar el esquema compartido `tickets` de Supabase

Todos usan el mismo esquema `tickets` y comparten el tablero: lo que mueve uno lo ven los demás.

Hay dos usuarios distintos y conviene no confundirlos. El **usuario de la base** (`alumno01` a `alumno15`, o `facilitador`) va en la cadena de conexión y lo usa la API para llegar a PostgreSQL. El **usuario de la app** (inicial y apellido, como `lparedes`) es con el que cada persona ingresa en la web y al que se le asignan tickets.

| Quién | Qué puede hacer en `tickets` |
|---|---|
| `facilitador` | Crear y alterar tablas, y leer y escribir filas. Es dueño de las tablas. |
| Alumnos (rol de grupo `tickets_app`) | Leer, insertar, editar y borrar filas. No crean, alteran ni borran tablas. |

El esquema y los permisos ya están creados en la base del taller con `scripts/supabase-esquema-tickets.sql` y se probaron con los 16 usuarios. No hace falta volver a ejecutar el script.

### 5.1 Antes de clase: inicializar con `facilitador`

Las tablas las crea la API la primera vez que arranca, y solo `facilitador` tiene permiso para crearlas. En ese mismo arranque se cargan los usuarios de la app y sus tickets.

1. Copia en `data/privado/` los archivos `usuarios.json` y `tickets.json` del paquete de datos privados del taller. Esa carpeta está en `.gitignore`.
2. Configura la conexión y arranca:

```powershell
dotnet user-secrets set "BaseDeDatos:Proveedor" "PostgreSql" --project src/Viamatica.Tickets.Api
dotnet user-secrets set "ConnectionStrings:PostgreSql" "Host=<host-del-pooler>;Port=5432;Database=postgres;Username=facilitador.<id-del-proyecto>;Password=<clave>;SSL Mode=Require;Search Path=tickets;Maximum Pool Size=1" --project src/Viamatica.Tickets.Api
dotnet run --project src/Viamatica.Tickets.Api
```

La API crea las tablas `tk_*` en `tickets` y carga las semillas públicas y las privadas. Levanta también la web, ingresa con tu usuario administrador y comprueba en Usuarios que están todos los participantes.

Si un alumno arranca la API antes de este paso, falla con un error de permiso al crear tablas. Basta con inicializar y volver a arrancar.

### 5.2 Cada alumno

Clona el repositorio ya construido y configura la conexión con su usuario de la base. No necesita `data/privado/`: la base ya está sembrada.

```powershell
dotnet user-secrets set "BaseDeDatos:Proveedor" "PostgreSql" --project src/Viamatica.Tickets.Api
dotnet user-secrets set "ConnectionStrings:PostgreSql" "Host=<host-del-pooler>;Port=5432;Database=postgres;Username=alumnoNN.<id-del-proyecto>;Password=<clave>;SSL Mode=Require;Search Path=tickets;Maximum Pool Size=1" --project src/Viamatica.Tickets.Api
```

- `Search Path=tickets` es obligatorio: sin él, la API buscaría las tablas en el esquema personal del alumno.
- `Maximum Pool Size=1` es obligatorio: cada usuario tiene un límite de 4 conexiones y la App Deprati ya usa 2.
- Para volver a SQLite: `dotnet user-secrets remove "BaseDeDatos:Proveedor" --project src/Viamatica.Tickets.Api`.

### 5.3 Volver a empezar con los datos de ejemplo

Desde el editor SQL de Supabase, como `postgres`, sigue la sección «Vaciar los datos» al final de `scripts/supabase-esquema-tickets.sql`. Después repite el paso 5.1.

## 6. Tokens personales para el taller del MCP

Cada persona crea el suyo en la web, en Perfil → Tokens personales, y lo guarda como variable de entorno de su usuario de Windows:

```powershell
[Environment]::SetEnvironmentVariable("TICKETS_TOKEN", "<token>", "User")
```

El token solo se muestra al crearlo. Lo que haga el servidor MCP con él queda en el historial a nombre de su dueño y con el nombre del token como vía. El servidor MCP se construye con `plan/02-construir-mcp-tickets.md`.

Una limitación que conviene conocer: como cada alumno corre su API contra la base compartida, su usuario de la base puede leer la tabla de usuarios de la app, incluidos los hashes de las claves. Para un taller con claves desechables es aceptable. Para un uso real, la API debe correr en un solo servidor y nadie más debe tener acceso a la base.

## 7. Publicar

Cuando la fase 5 esté aprobada, confirma el push que propone Claude Code y abre el pull request hacia `main`.
