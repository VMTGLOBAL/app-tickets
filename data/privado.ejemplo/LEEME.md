# Datos privados

Copia esta carpeta como `data/privado/` y edita `usuarios.json` con las personas reales y una clave inicial para cada una (mínimo 8 caracteres). `data/privado/` está en `.gitignore`: nunca se sube.

También puedes agregar un `tickets.json` con el mismo formato de `data/tickets.json` para asignar tickets a esas personas. Si omites `numero`, cada ticket toma el siguiente número de su proyecto.

Los archivos se leen en cada arranque y nunca duplican: un usuario se crea solo si su alias no existe, y un ticket solo si su responsable se creó en ese mismo arranque. Un usuario que ya existe no se toca; su clave y sus datos se administran desde la página Usuarios de la web.
