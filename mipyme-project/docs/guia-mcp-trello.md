# Guía: configurar el MCP de Trello en OpenCode

Esta guía explica cómo conectar OpenCode con Trello mediante un servidor **MCP** (Model Context Protocol) para que el agente pueda listar tableros, crear tarjetas, moverlas, comentar y consultar el avance del proyecto.

> **Advertencia de seguridad:** el token de Trello da acceso de lectura y escritura a **todos** tus tableros. Nunca lo subas a Git, no lo compartas y no lo muestres en capturas de pantalla.

---

## 1. ¿Qué es MCP?

MCP es un estándar que permite que un cliente (OpenCode, Claude Desktop, Cursor, etc.) use herramientas externas. El servidor MCP de Trello recibe órdenes del agente y las traduce en llamadas a la API de Trello.

Con el servidor `atlassian-trello-mcp` tendrás 50 herramientas, entre ellas:

| Herramienta | Uso |
| --- | --- |
| `list_boards` | Listar tableros |
| `get_board_details` | Ver listas y tarjetas de un tablero |
| `get_lists` | Listar las columnas de un tablero |
| `create_card` | Crear una tarjeta |
| `update_card` / `move_card` | Editar o mover una tarjeta |
| `trello_add_comment` | Comentar una tarjeta |
| `trello_search` | Buscar tableros, tarjetas y miembros |
| `trello_create_checklist` | Crear listas de verificación |

---

## 2. Requisitos

- **Node.js 20 o superior** (incluye `npm` y `npx`).
- **OpenCode** instalado y funcionando.
- Una cuenta de **Trello** con acceso al tablero del proyecto.

Comprueba las versiones en una terminal:

```bash
node -v
npx -v
```

Si `node` no existe, instala Node.js desde <https://nodejs.org> y vuelve a abrir la terminal.

---

## 3. Obtener las credenciales de Trello

Necesitas dos valores: **API key** y **token**.

### 3.1 Crear un Power-Up

1. Entra a <https://trello.com/power-ups/admin>.
2. Pulsa **New**.
3. Completa el formulario:
   - **Name**: por ejemplo `OpenCode MCP - TuNombre`.
   - **Workspace**: el workspace del proyecto.
   - **Iframe connector URL**: `https://localhost` (no se usa, pero es obligatorio).
   - **Email**, **Support contact** y **Author**: tus datos.
4. Pulsa **Create**.

### 3.2 Generar la API key

1. En la página del Power-Up, abre **API key**.
2. Pulsa **Generate a new API key**.
3. Copia la **API key**. No necesitas el *Secret*.

### 3.3 Generar el token

En la misma página busca el enlace **Token** de la frase *"manually generate a Token"* y pulsa **Allow**. También puedes abrir directamente:

```text
https://trello.com/1/authorize?expiration=30days&scope=read,write&response_type=token&name=OpenCodeMCP&key=TU_API_KEY
```

Sustituye `TU_API_KEY` por tu clave. Para un trabajo de clase se recomienda `expiration=30days`; si el proyecto dura más, usa `expiration=never` y revoca el token al terminar.

Copia el **token** que muestra Trello.

---

## 4. Guardar las credenciales de forma segura

Crea la carpeta de secretos **fuera del repositorio** del proyecto:

- **Windows:** `C:\Users\TU_USUARIO\.config\opencode\secrets\`
- **Linux/macOS:** `~/.config/opencode/secrets/`

Dentro crea el archivo `trello.env`:

```dotenv
# Credenciales de Trello. No versionar.
TRELLO_API_KEY=TU_API_KEY
TRELLO_TOKEN=TU_TOKEN
```

Agrega la carpeta a tu `.gitignore` global o al `.gitignore` del proyecto si la creaste dentro de él:

```gitignore
.env
trello.env
secrets/
```

---

## 5. Configurar OpenCode

Tienes dos opciones. La **B** es la recomendada porque no guarda el token dentro de la configuración de OpenCode.

### Opción A: rápida (para practicar)

El comando `opencode mcp add` escribe la configuración por ti:

```bash
opencode mcp add --global trello --env TRELLO_API_KEY=TU_API_KEY --env TRELLO_TOKEN=TU_TOKEN -- npx -y atlassian-trello-mcp
```

> Esta opción guarda el token en `opencode.jsonc`. Úsala solo en tu equipo y nunca subas ese archivo a Git.

### Opción B: recomendada (lanzador + `trello.env`)

1. Crea el archivo `trello-mcp.mjs` junto a `trello.env`, en la misma carpeta de secretos:

```js
#!/usr/bin/env node
// Lanza el MCP de Trello leyendo las credenciales de trello.env.
import { readFileSync } from "node:fs";
import { spawn } from "node:child_process";
import { dirname, join } from "node:path";
import { fileURLToPath } from "node:url";

const here = dirname(fileURLToPath(import.meta.url));
const envPath = join(here, "trello.env");
const env = { ...process.env };

for (const line of readFileSync(envPath, "utf8").split(/\r?\n/)) {
  const trimmed = line.trim();
  if (!trimmed || trimmed.startsWith("#")) continue;
  const separator = trimmed.indexOf("=");
  if (separator > 0) {
    env[trimmed.slice(0, separator).trim()] = trimmed.slice(separator + 1).trim();
  }
}

if (!env.TRELLO_API_KEY || !env.TRELLO_TOKEN) {
  console.error(`Faltan TRELLO_API_KEY y/o TRELLO_TOKEN en ${envPath}`);
  process.exit(2);
}

const comspec = process.env.ComSpec || "C:\\Windows\\System32\\cmd.exe";
const child =
  process.platform === "win32"
    ? spawn(comspec, ["/d", "/s", "/c", "npx -y atlassian-trello-mcp"], {
        stdio: "inherit",
        env,
        windowsHide: true,
      })
    : spawn("npx", ["-y", "atlassian-trello-mcp"], { stdio: "inherit", env });

child.on("exit", (code) => process.exit(code ?? 0));
child.on("error", (error) => {
  console.error(`No se pudo iniciar el MCP de Trello: ${error.message}`);
  process.exit(1);
});
```

2. Edita tu configuración de OpenCode:

- **Global:** `~/.config/opencode/opencode.jsonc`
- **Del proyecto:** `opencode.json` o `.opencode/opencode.json`

Agrega el servidor. El formato depende de tu versión de OpenCode:

**OpenCode V1** (nombres directamente bajo `mcp`):

```jsonc
{
  "mcp": {
    "trello": {
      "type": "local",
      "command": [
        "node",
        "C:/Users/TU_USUARIO/.config/opencode/secrets/trello-mcp.mjs"
      ]
    }
  }
}
```

**OpenCode V2** (dentro de `mcp.servers`):

```jsonc
{
  "mcp": {
    "servers": {
      "trello": {
        "type": "local",
        "command": [
          "node",
          "C:/Users/TU_USUARIO/.config/opencode/secrets/trello-mcp.mjs"
        ]
      }
    }
  }
}
```

> Usa barras `/` o `\\` dobles en las rutas de Windows. No uses barras simples `\`.

3. Reinicia OpenCode para que cargue el nuevo servidor.

---

## 6. Verificar la conexión

En una terminal:

```bash
opencode mcp list
```

Debes ver una línea parecida a:

```text
✓ trello   connected
```

También puedes abrir OpenCode, ejecutar `/mcps` y comprobar el estado del servidor.

Prueba una consulta sencilla:

```text
Lista mis tableros de Trello
```

Si responde con tus tableros, la integración está lista.

---

## 7. Ejercicio guiado para clase

1. Pide al agente: **"Lista mis tableros de Trello"**.
2. Elige el tablero del proyecto y pide: **"Muéstrame las listas de ese tablero"**.
3. Crea una tarjeta:

```text
Crea una tarjeta en la lista "Por Hacer" con el título
"Prueba MCP - TuNombre" y la descripción
"Tarjeta creada desde OpenCode usando MCP".
```

4. Agrega un comentario:

```text
Agrega el comentario "Primera integración MCP funcionando" a la tarjeta "Prueba MCP - TuNombre".
```

5. Muévela a la lista **Hecho** y verifica el cambio en el navegador.

---

## 8. Modo solo lectura (opcional, para practicar sin riesgo)

Puedes iniciar el servidor sin herramientas de escritura. En la configuración agrega la variable:

```jsonc
"environment": {
  "TRELLO_READ_ONLY": "true"
}
```

Con esto el agente solo podrá consultar tableros, listas y tarjetas. Para crear tarjetas, cambia a `"false"` o elimina la variable y reinicia.

---

## 9. Seguridad

- El token permite **leer y escribir en todos tus tableros**. No existe un permiso por tablero.
- No subas `trello.env`, `opencode.jsonc` con secretos ni capturas donde aparezcan.
- Si sospechas que el token se filtró, revócalo en <https://trello.com/account> y genera uno nuevo.
- Usa `expiration=30days` para trabajos temporales.
- Revisa siempre lo que el agente va a escribir antes de aprobarlo.

---

## 10. Solución de problemas

| Síntoma | Causa probable | Solución |
| --- | --- | --- |
| `npx: command not found` | Node.js no instalado o no está en el PATH | Instala Node.js 20+ y reinicia la terminal |
| `trello` no aparece en `opencode mcp list` | Configuración en el archivo equivocado o JSON inválido | Revisa la ruta, valida el JSON y reinicia OpenCode |
| `✓ trello` pero las herramientas fallan con 401 | API key o token incorrectos | Verifica que no haya espacios ni comillas extra |
| El servidor no conecta en Windows | Ruta con barras simples o `cmd.exe` no encontrado | Usa `/` o `\\` y el lanzador de la Opción B |
| La primera conexión tarda | `npx` descarga el paquete | Espera o ejecuta `npx -y atlassian-trello-mcp --help` una vez |
| El agente no ve las herramientas | OpenCode no se reinició | Cierra y vuelve a abrir OpenCode |
| `spawn cmd.exe ENOENT` | `cmd.exe` no está en el PATH | Usa `process.env.ComSpec` como en el lanzador de la guía |

Para ver más detalles de la conexión:

```bash
opencode mcp list --print-logs
```

---

## 11. Referencias

- Power-Ups de Trello: <https://trello.com/power-ups/admin>
- Servidor MCP utilizado: <https://github.com/agrath/Trello-Desktop-MCP>
- Especificación MCP: <https://modelcontextprotocol.io>
- Documentación de OpenCode: <https://opencode.ai/docs/mcp-servers/>
