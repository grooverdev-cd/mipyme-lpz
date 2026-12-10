# Plantilla de proyecto para estudiantes (SIS-0321)

Esta plantilla sirve como punto de partida para organizar el trabajo del proyecto de aula. No es una entrega obligatoria: es una guía para que cada equipo sepa **qué hacer, en qué orden y cómo demostrar que está terminado**.

## 1. Tablero plantilla

- **Trello:** <https://trello.com/b/4dHdW9v0/plantilla-proyecto-mipyme-sis-0321>
- Está en el workspace **SIS-0321**, es público y está marcado como plantilla.

### Cómo usarla

1. Abre el enlace del tablero plantilla.
2. Pulsa **Crear tablero a partir de la plantilla** (o **Menú → Más → Copiar tablero**).
3. Renómbralo con el nombre del proyecto y el nombre del equipo.
4. Elimina las tarjetas que no apliquen y agrega las que falten.
5. Comparte el tablero con los integrantes del equipo.

> No trabajen directamente sobre la plantilla: cópienla primero.

## 2. Estructura del tablero

| Lista | Uso |
| --- | --- |
| **Por Hacer** | Todo lo que falta, priorizado |
| **En Curso** | Lo que se está trabajando ahora |
| **En Revisión** | Listo, pendiente de revisión del equipo o del docente |
| **Hecho** | Cumple todos los criterios de aceptación |

Regla práctica: máximo **2 tarjetas en En Curso** por persona.

## 3. Etiquetas y colores

| Etiqueta | Color | Se usa para |
| --- | --- | --- |
| **Backend** | Azul | Endpoints, servicios y validaciones |
| **Domain** | Morado | Entidades y reglas de negocio |
| **Database** | Naranja | Esquema, consultas y migraciones |
| **Docs** | Verde | README, UML, informe y presentación |
| **Setup** | Amarillo | Configuración inicial y repositorio |
| **Testing** | Celeste | Pruebas unitarias y de integración |
| **DevOps** | Lima | Docker, CI/CD, despliegue y demo |
| **Bug Fix** | Rojo | Corrección de errores |

Toda tarjeta debe tener **al menos una etiqueta**.

## 4. Cómo escribir una tarjeta

Usa siempre esta estructura en la descripción:

```markdown
## Objetivo
¿Qué se quiere lograr y para qué?

## Criterios de aceptación
- Condición verificable 1
- Condición verificable 2
- Condición verificable 3

## Entregable
- Archivo, endpoint, documento o demo que lo evidencia.
```

Una tarjeta debe ser una **tarea verificable**, no un tema general. Si una tarjeta tiene más de 3 o 4 días de trabajo, divídela.

## 5. Flujo de trabajo

1. La tarjeta está en **Por Hacer** con objetivo y criterios claros.
2. Al empezar, se mueve a **En Curso** y se asigna a una persona.
3. Al terminar, se mueve a **En Revisión** con un comentario que indique qué se hizo y dónde verlo.
4. Otro integrante revisa los criterios de aceptación.
5. Si cumple, se mueve a **Hecho**. Si no, vuelve a **En Curso** con un comentario.

## 6. Definición de terminado (Definition of Done)

Una tarjeta se considera terminada cuando:

- Cumple todos los criterios de aceptación.
- El código compila y el proyecto arranca desde cero.
- No rompe otras funcionalidades.
- Está documentada o tiene un ejemplo de uso.
- Tiene pruebas cuando corresponde.
- Otro integrante del equipo pudo verificarla.
- El cambio está subido al repositorio.

## 7. Backlog de ejemplo incluido en la plantilla

| # | Tarjeta | Etiqueta |
| --- | --- | --- |
| 1 | Cómo usar esta plantilla | Setup |
| 2 | Definir el caso de negocio y el alcance | Docs |
| 3 | Configurar el repositorio y la rama de trabajo | Setup |
| 4 | Modelar el dominio y las reglas de negocio | Domain |
| 5 | Diseñar el esquema de base de datos | Database |
| 6 | Implementar el script o migración inicial | Database |
| 7 | Implementar el primer caso de uso de consulta | Backend |
| 8 | Implementar la operación principal de escritura | Backend |
| 9 | Manejar errores con ProblemDetails | Backend |
| 10 | Documentar la API y el caso funcional | Docs |
| 11 | Crear los diagramas UML | Docs |
| 12 | Escribir pruebas unitarias de las reglas | Testing |
| 13 | Escribir pruebas de integración de endpoints | Testing |
| 14 | Dockerizar la aplicación | DevOps |
| 15 | Revisar seguridad y configuración | Backend |
| 16 | Configurar el MCP de Trello (opcional) | Docs |
| 17 | Preparar el informe y la presentación final | Docs |
| 18 | Preparar la demo final | DevOps |
| 19 | Desplegar la aplicación (opcional) | DevOps |

Cada equipo puede adaptar, quitar o agregar tarjetas según su caso de negocio.

## 8. Rúbrica sugerida (100 puntos)

| Criterio | Puntos |
| --- | --- |
| Caso de negocio y alcance | 10 |
| Modelo de dominio y base de datos | 15 |
| Funcionalidad principal completa | 25 |
| Validaciones y manejo de errores | 15 |
| Pruebas unitarias y de integración | 15 |
| Documentación, README y UML | 10 |
| Demo y presentación | 10 |

## 9. Evidencias que deben quedar en Trello

- Tarjetas con descripción y criterios de aceptación.
- Comentarios con el avance y los enlaces a commits o archivos.
- Tarjetas en **Hecho** que realmente cumplan los criterios.
- Uso coherente de etiquetas.
- Checkboxes marcados en las tarjetas que los tengan.

## 10. Errores comunes que la plantilla ayuda a evitar

- Tener una sola tarjeta gigante llamada “Hacer el proyecto”.
- Mover tarjetas a **Hecho** sin verificar criterios.
- No documentar cómo arrancar el sistema.
- Olvidar las pruebas o la demo.
- Subir credenciales o archivos de entorno al repositorio.

---

## Referencia adicional

Para conectar OpenCode con Trello mediante MCP, consulta:

- `mipyme-project/docs/guia-mcp-trello.md`
