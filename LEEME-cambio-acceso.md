# Cambio: inicio de sesión y tokens personales

Este ZIP no trae código ni el README. Trae el encargo para Claude Code, los documentos de la app con el acceso ya descrito y la configuración de Claude. Está armado sobre tu rama `construccion-inicial` (commit f85b197), con tus cambios de la fase 5 incluidos.

1. Parte de tu rama más reciente: `git switch construccion-inicial`, `git pull` y `git switch -c acceso`.
2. Copia el contenido de este ZIP sobre la raíz del repositorio y acepta reemplazar.
3. Revisa con `git diff` que solo cambian documentos, configuración y datos de ejemplo. Haz commit: `git commit -am "Especificación del acceso"` (y `git add` de los archivos nuevos).
4. Detén la API y borra `src/Viamatica.Tickets.Api/tickets.db`.
5. Copia en `data/privado/` los dos archivos del paquete de datos privados del taller.
6. Abre `claude`, elige `/model opusplan`, activa Plan Mode y pega:

   Lee plan/03-agregar-acceso.md y sigue sus instrucciones. Preséntame el plan y espera mi aprobación antes de escribir código.
