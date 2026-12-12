# SIS-0321 · Inventario y reposición

Proyecto de aula para una MiPyme comercial de La Paz. ASP.NET Core Web API .NET 10 y PostgreSQL 18.7-trixie, ambos en Docker. Los datos de ejemplo son ficticios.

## 1. Datos generales del proyecto

| Dato | Detalle |
| --- | --- |
| **Nombre** | MiPymes · Inventario y reposición |
| **Código de curso** | SIS-0321 |
| **Tipo de proyecto** | Proyecto de aula |
| **Caso de negocio** | Control de existencias y reposición de una MiPyme comercial de La Paz |
| **Solución** | `MiPymes.sln` |
| **Arquitectura** | Clean Architecture en cuatro capas: Domain, Application, Infrastructure y Api |
| **Backend** | ASP.NET Core Web API sobre .NET 10 |
| **Base de datos** | PostgreSQL 18.7-trixie |
| **Acceso a datos** | Npgsql (consultas SQL y transacciones) |
| **Contenedores** | Docker y Docker Compose |
| **Documentación** | Diagramas UML en `docs/uml` y fuentes PlantUML en `docs/models-uml` |

## 2. Objetivo general

Implementar una API que permita controlar las existencias de los productos de una MiPyme, registrar entradas y salidas de inventario sin dejar saldos negativos y detectar automáticamente los productos que están por debajo de su mínimo, aplicando una arquitectura por capas que separe las reglas de negocio de la infraestructura y de la interfaz HTTP.

## 3. Objetivos específicos

1. **Modelar el dominio del inventario.** Representar productos, existencias, mínimos y movimientos, junto con las reglas de negocio (cálculo de brecha y validación de salidas).
2. **Definir los casos de uso y el contrato de persistencia.** Centralizar las operaciones del inventario en la capa Application mediante una interfaz que desacople la lógica de PostgreSQL.
3. **Implementar la persistencia en PostgreSQL.** Resolver las consultas de existencias y el registro de movimientos con transacciones y bloqueo de fila para evitar condiciones de carrera.
4. **Exponer la API HTTP.** Publicar los endpoints de consulta y escritura con validación de entrada y respuestas de error estandarizadas con ProblemDetails.
5. **Preparar el esquema y los datos de ejemplo.** Crear las tablas, restricciones e índices, y cargar una semilla que permita reproducir el primer caso funcional.
6. **Contenerizar y documentar la solución.** Ejecutar la API y la base de datos con Docker Compose y dejar evidencia del diseño en el README y en los diagramas UML.

## 4. Desarrollo por proyecto

La solución se organiza en cuatro proyectos dentro de `src`, con dependencias que apuntan siempre hacia el dominio:

```
mipyme-project/
├── MiPymes.sln
├── compose.yaml
├── Dockerfile
├── database/
│   └── 001-inventario.sql
├── docs/
│   ├── plantilla-proyecto.md
│   ├── guia-mcp-trello.md
│   ├── models-uml/        # Fuentes PlantUML
│   └── uml/               # Diagramas exportados en PNG
└── src/
    ├── Domain/            # MiPymes.Domain
    ├── Application/       # MiPymes.Application
    ├── Infrastructure/    # MiPymes.Infrastructure
    └── Api/               # MiPymes.Api
```

### 4.1. `src/Domain` — MiPymes.Domain

Contiene el modelo del negocio sin dependencia de PostgreSQL ni de ASP.NET.

- `TipoMovimiento`: enumera las entradas y salidas.
- `Movimiento`: registro inmutable con producto, tipo y cantidad.
- `Existencia`: registro inmutable con id, nombre, mínimo y saldo.
  - `Brecha`: calcula cuánto falta para alcanzar el mínimo (`Math.Max(0, Minimo - Saldo)`).
  - `Admite(movimiento)`: impide una salida mayor al saldo disponible.

**Desarrollo:** define los tipos y las dos reglas centrales del sistema; cualquier capa superior las reutiliza sin duplicarlas.

### 4.2. `src/Application` — MiPymes.Application

Orquesta los casos de uso y define el contrato que debe cumplir la persistencia.

- `IInventarioStore`: contrato con las operaciones de consulta, listado, registro de movimientos, cambio de mínimo y versión de la base.
- `InventarioService`: implementa los casos de uso; filtra y ordena las alertas de reposición por brecha descendente y luego por id.
- `EstadoMovimiento` y `ResultadoMovimiento`: expresan si un movimiento se registró, si el producto no existe o si el saldo es insuficiente.

**Desarrollo:** la capa depende solo de Domain. La implementación concreta de `IInventarioStore` se inyecta desde Infrastructure, lo que permite cambiar la persistencia sin tocar los casos de uso.

### 4.3. `src/Infrastructure` — MiPymes.Infrastructure

Implementa el contrato de Application con PostgreSQL mediante Npgsql.

- `PostgresInventarioStore` calcula el saldo con una suma de entradas menos salidas agrupada por producto.
- El registro de movimientos abre una transacción, bloquea la fila del producto con `SELECT ... FOR UPDATE`, verifica el saldo y recién entonces inserta el movimiento.
- Los errores de negocio se devuelven como estado (`ProductoInexistente`, `SaldoInsuficiente`) en lugar de excepciones.
- `CambiarMinimoAsync` actualiza el mínimo y devuelve la existencia resultante dentro de la misma transacción.
- `ConsultarVersionAsync` obtiene la versión real del servidor PostgreSQL.

**Desarrollo:** garantiza consistencia ante solicitudes concurrentes del mismo producto y concentra todo el SQL en una sola clase.

### 4.4. `src/Api` — MiPymes.Api

Expone la funcionalidad por HTTP y compone las capas.

- Registra `IInventarioStore` como singleton, `InventarioService` como scoped y habilita `ProblemDetails` para los errores.
- Traduce las solicitudes a los tipos del dominio y valida producto, cantidad y tipo antes de llamar al servicio.
- Responde `400` ante datos inválidos, `404` si el producto no existe, `409` si la salida supera el saldo y `503` si PostgreSQL no está disponible.

| Método y ruta | Resultado |
| --- | --- |
| GET / | Información del proyecto y rutas disponibles |
| GET /salud | Estado y versión real de PostgreSQL |
| GET /productos | Productos con mínimo, existencia y brecha |
| GET /productos/01a22ee6-b000-7001-8000-000000000001/existencia | Existencia de un producto |
| POST /movimientos | Registra entrada o salida y devuelve el saldo resultante |
| PATCH /productos/01a22ee6-b000-7002-8000-000000000003/minimo | Actualiza el mínimo con el JSON `{"minimo":7}` |
| GET /alertas-reposicion | Cantidad y detalle de productos bajo mínimo |

### 4.5. `database` — Esquema y datos de ejemplo

`database/001-inventario-v2.sql` crea las tablas `productos` y `movimientos` con sus restricciones, el índice `ix_movimientos_producto` y la semilla inicial (Arroz, Aceite y Harina con sus saldos de entrada). Se ejecuta al inicializar un volumen nuevo; una modificación posterior del esquema requiere una migración.

### 4.6. `compose.yaml`, `Dockerfile` y `docs`

- `Dockerfile` compila con la imagen SDK y ejecuta con la imagen de ASP.NET Core.
- `compose.yaml` define los servicios `api` y `db`, y espera una base saludable antes de arrancar la API.
- `docs/` reúne la plantilla de trabajo, la guía del MCP de Trello y los diagramas UML (casos de uso, clases, componentes, despliegue, estados, objetos, paquetes, actividades y secuencia).

## 5. Arrancar

Abre una terminal en la carpeta que contiene **compose.yaml** y **Dockerfile**. Con Docker Desktop iniciado en modo Linux, o Docker Engine con Compose, ejecuta:

    docker compose up --build -d
    docker compose ps

La primera ejecución requiere acceso a los registros de imágenes y a NuGet desde Docker. El SDK y los paquetes se descargan durante la construcción de la imagen. No necesitas instalarlos en el equipo. Abre [http://localhost:8080/salud](http://localhost:8080/salud) y comprueba que el campo `postgres` empieza por `18.7`.

La API escucha solo en la máquina anfitriona. PostgreSQL queda en la red interna de Compose y la API llega a él como `db:5432`. Si el puerto 8080 está ocupado, crea un archivo `.env` junto al Compose con `API_PORT=8081` y usa ese puerto en los ejemplos. La contraseña predeterminada es solo para el ejemplo local. Para otro entorno, define `POSTGRES_PASSWORD` antes de inicializar el volumen nuevo y protege el acceso a la API. El archivo `.env` está excluido del repositorio y de la imagen.

## 6. Primer caso funcional

En un volumen nuevo, Arroz tiene id 1, existencia 10 y mínimo 10. Ejecuta en PowerShell:

    $base = 'http://localhost:8080'
    Invoke-RestMethod "$base/productos/1/existencia"
    $movimiento = @{ productoId = 1; tipo = 'salida'; cantidad = 3 } | ConvertTo-Json
    Invoke-RestMethod "$base/movimientos" -Method Post -ContentType 'application/json' -Body $movimiento
    Invoke-RestMethod "$base/alertas-reposicion" | ConvertTo-Json -Depth 5

Resultado esperado: existencia 7 y una alerta de Arroz con brecha 3. Una salida posterior de 8 debe devolver HTTP 409 y conservar existencia 7. Si actualizas el mínimo a 7 mediante PATCH, desaparece la alerta. Registra la salida observada con el identificador de la prueba. Si repites el POST, se registrará otro movimiento válido; el caso anterior supone un volumen nuevo o un saldo inicial de 10.

Para detener los servicios y conservar los datos, usa `docker compose down`. El volumen es propio del proyecto Compose. Cambiar la contraseña en el archivo .env después de inicializar la base no cambia la contraseña de PostgreSQL que ya existe.
