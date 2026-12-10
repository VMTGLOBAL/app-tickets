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
| 2 · Dominio | Que cada regla R1 a R20 tenga prueba y que los mensajes de error se entiendan. |
| 3 · API | Las respuestas del recorrido con `Invoke-RestMethod`, sobre todo el 401 y el 400 de la regla R12. |
| 4 · Web | La lista de comprobación manual, en el navegador. |
| 5 · Cierre | Los hallazgos del subagente `revisor-calidad` y el README. |

## 4. Probar en el navegador (después de la fase 4)

En dos terminales:

```powershell
dotnet run --project src/Viamatica.Tickets.Api
dotnet run --project src/Viamatica.Tickets.Web
```

Abre http://localhost:5190 y comprueba:

- Aparece el proyecto de ejemplo con 28 tickets: 8 en Hecho, 2 en curso y 18 por hacer.
- Sin elegir usuario en «Actuar como», las acciones de escritura están desactivadas.
- Con un usuario elegido: mover un ticket de «Por hacer» a «En curso» arrastrando, y otro con el menú de la tarjeta.
- Pasar un ticket a «Hecho» pide la nota de resolución; sin ella, se ve el mensaje de la regla.
- El detalle del ticket muestra el historial con quién y cuándo.
- Crear un ticket nuevo: recibe la siguiente clave del proyecto.
- En el flujo del proyecto, agregar un estado y una transición, y verlos en el tablero.
- A 360 px de ancho, las columnas del tablero quedan una debajo de otra.

## 5. Conectar el esquema compartido `tickets` de Supabase

Todos usan el mismo esquema `tickets` y comparten el tablero: lo que mueve uno lo ven los demás. Cada persona entra con su propio usuario de la base del taller (`alumno01` a `alumno15`, o `facilitador`).

| Quién | Qué puede hacer en `tickets` |
|---|---|
| `facilitador` | Crear y alterar tablas, y leer y escribir filas. Es dueño de las tablas. |
| Alumnos (rol de grupo `tickets_app`) | Leer, insertar, editar y borrar filas. No crean, alteran ni borran tablas. |

El esquema y los permisos ya están creados en la base del taller con `scripts/supabase-esquema-tickets.sql` y se probaron con los 16 usuarios. No hace falta volver a ejecutar el script.

### 5.1 Antes de clase: inicializar con `facilitador`

Las tablas las crea la API la primera vez que arranca, y solo `facilitador` tiene permiso para crearlas. Hazlo antes de que lleguen los alumnos:

```powershell
dotnet user-secrets set "BaseDeDatos:Proveedor" "PostgreSql" --project src/Viamatica.Tickets.Api
dotnet user-secrets set "ConnectionStrings:PostgreSql" "Host=<host-del-pooler>;Port=5432;Database=postgres;Username=facilitador.<id-del-proyecto>;Password=<clave>;SSL Mode=Require;Search Path=tickets;Maximum Pool Size=1" --project src/Viamatica.Tickets.Api
dotnet run --project src/Viamatica.Tickets.Api
```

La API crea las tablas `tk_*` en `tickets` y carga las semillas. Comprueba en http://localhost:5180/api/proyectos que aparece el proyecto de ejemplo y detén la API.

Si un alumno arranca la API antes de este paso, falla con un error de permiso al crear tablas. Basta con inicializar y volver a arrancar.

### 5.2 Cada alumno

Los mismos dos comandos de user-secrets, con su usuario y su clave:

```powershell
dotnet user-secrets set "BaseDeDatos:Proveedor" "PostgreSql" --project src/Viamatica.Tickets.Api
dotnet user-secrets set "ConnectionStrings:PostgreSql" "Host=<host-del-pooler>;Port=5432;Database=postgres;Username=alumnoNN.<id-del-proyecto>;Password=<clave>;SSL Mode=Require;Search Path=tickets;Maximum Pool Size=1" --project src/Viamatica.Tickets.Api
```

- `Search Path=tickets` es obligatorio: sin él, la API buscaría las tablas en el esquema personal del alumno.
- `Maximum Pool Size=1` es obligatorio: cada usuario tiene un límite de 4 conexiones y la App Deprati ya usa 2.
- Para volver a SQLite: `dotnet user-secrets remove "BaseDeDatos:Proveedor" --project src/Viamatica.Tickets.Api`.

### 5.3 Volver a empezar con los datos de ejemplo

Desde el editor SQL de Supabase, como `postgres`, sigue la sección «Vaciar los datos» al final de `scripts/supabase-esquema-tickets.sql`. Después repite el paso 5.1.

## 6. Crear la clave de API para el taller del MCP

```powershell
dotnet user-secrets set "Integraciones:Claves:claude" "<clave larga y aleatoria>" --project src/Viamatica.Tickets.Api
```

La clave queda asociada al usuario de integración `claude` de las semillas. Todo cambio hecho con ella aparece en el historial a su nombre.

## 7. Publicar

Cuando la fase 5 esté aprobada, confirma el push que propone Claude Code y abre el pull request hacia `main`.
