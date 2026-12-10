# SIS-0321 · Inventario y reposición

Proyecto de aula para una MiPyme comercial de La Paz. ASP.NET Core Web API .NET 10 y PostgreSQL 18.7-trixie, ambos en Docker. Los datos de ejemplo son ficticios.

## Arrancar

Abre una terminal en la carpeta que contiene **compose.yaml** y **Dockerfile**. Con Docker Desktop iniciado en modo Linux, o Docker Engine con Compose, ejecuta:

    docker compose up --build -d
    docker compose ps

La primera ejecución requiere acceso a los registros de imágenes y a NuGet desde Docker. El SDK y los paquetes se descargan durante la construcción de la imagen. No necesitas instalarlos en el equipo. Abre [http://localhost:8080/salud](http://localhost:8080/salud) y comprueba que el campo `postgres` empieza por `18.7`.

La API escucha solo en la máquina anfitriona. PostgreSQL queda en la red interna de Compose y la API llega a él como `db:5432`. Si el puerto 8080 está ocupado, crea un archivo `.env` junto al Compose con `API_PORT=8081` y usa ese puerto en los ejemplos. La contraseña predeterminada es solo para el ejemplo local. Para otro entorno, define `POSTGRES_PASSWORD` antes de inicializar el volumen nuevo y protege el acceso a la API. El archivo `.env` está excluido del repositorio y de la imagen.

## Primer caso funcional

En un volumen nuevo, Arroz tiene id 1, existencia 10 y mínimo 10. Ejecuta en PowerShell:

    $base = 'http://localhost:8080'
    Invoke-RestMethod "$base/productos/1/existencia"
    $movimiento = @{ productoId = 1; tipo = 'salida'; cantidad = 3 } | ConvertTo-Json
    Invoke-RestMethod "$base/movimientos" -Method Post -ContentType 'application/json' -Body $movimiento
    Invoke-RestMethod "$base/alertas-reposicion" | ConvertTo-Json -Depth 5

Resultado esperado: existencia 7 y una alerta de Arroz con brecha 3. Una salida posterior de 8 debe devolver HTTP 409 y conservar existencia 7. Si actualizas el mínimo a 7 mediante PATCH, desaparece la alerta. Registra la salida observada con el identificador de la prueba. Si repites el POST, se registrará otro movimiento válido; el caso anterior supone un volumen nuevo o un saldo inicial de 10.

| Método y ruta | Resultado |
| --- | --- |
| GET /salud | Estado y versión real de PostgreSQL |
| GET /productos | Productos con mínimo, existencia y brecha |
| GET /productos/1/existencia | Existencia de un producto |
| POST /movimientos | Registra entrada o salida y devuelve el saldo resultante |
| PATCH /productos/1/minimo | Actualiza el mínimo con el JSON `{"minimo":7}` |
| GET /alertas-reposicion | Cantidad y detalle de productos bajo mínimo |

## Leer la solución desde el caso

- `src/Domain` contiene los tipos de inventario y reglas de negocio sin dependencia de PostgreSQL o ASP.NET.
- `src/Application` define los casos de uso y el contrato de persistencia. Usa el dominio para consultar y ordenar alertas.
- `src/Infrastructure` implementa el contrato con Npgsql. Cada movimiento bloquea el registro del producto, consulta el saldo y escribe dentro de una transacción.
- `src/Api` recibe las solicitudes HTTP y conecta los casos de uso con la implementación de PostgreSQL.
- `database/001-inventario.sql` crea las tablas y carga la semilla al inicializar un volumen nuevo. Una modificación posterior del esquema requiere una migración.
- `Dockerfile` compila con la imagen SDK y ejecuta con la imagen de ASP.NET Core. `compose.yaml` define ambos servicios y espera una base saludable antes de arrancar la API.

Para detener los servicios y conservar los datos, usa `docker compose down`. El volumen es propio del proyecto Compose. Cambiar la contraseña en el archivo .env después de inicializar la base no cambia la contraseña de PostgreSQL que ya existe.

