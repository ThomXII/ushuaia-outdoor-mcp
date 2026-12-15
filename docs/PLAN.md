# Ushuaia Outdoor MCP · Plan por etapas

**Objetivo del producto:** que Ushuaia Outdoor pase de "proyecto que funciona en mi PC" a **pieza de portfolio**: un repo público en GitHub, con tests, CI y un README que un recruiter entienda en 20 segundos.

## Dónde estamos hoy (relevado el 15/12/2026)

| Área | Estado |
|---|---|
| Funcionalidad | ✅ 5 tools + 1 prompt MCP funcionando y verificados con Open-Meteo real |
| Arquitectura | ✅ Separación clara: Tools / Services / Models / Prompts, con DI |
| Documentación interna | ✅ `CLAUDE.md` completo; `README.md` en español |
| Control de versiones | ❌ No es un repo git. Está en `Downloads\` |
| Portabilidad | ❌ `.mcp.json` tiene una ruta absoluta a tu usuario |
| Manejo de errores | ❌ Si Open-Meteo falla, el modelo recibe un error genérico |
| Calidad | ❌ Sin tests ni CI. `Today` es estático, así que no se puede testear por fecha |
| Detalle pendiente | ⚠️ `evaluar_salida` repite advertencias por hora ("91% prob…", "92% prob…") |
| Datos | ⚠️ Las 6 rutas tienen `approximate: true` |
| MCP | ⚠️ Faltan *resources* (la ficha de ruta) |

## El plan

| Etapa | Qué resuelve | Quién |
|---|---|---|
| 0 ✅ | Mover la carpeta y crear el repo vacío en GitHub | **Vos** (hecha) |
| 1 | Repo git, estructura `src/` + `tests/`, rutas portables, primer push | Claude Code |
| 2 | Robustez: errores de red, reintentos, `TimeProvider`, advertencias agrupadas | Claude Code |
| 3 | Tests unitarios + CI en GitHub Actions | Claude Code |
| 4 | MCP: *resources* de rutas + validación del catálogo al iniciar | Claude Code |
| — | Verificar los datos de las rutas y grabar un GIF de demo | **Vos** |
| 5 | README final (inglés + español), diagrama, release v1.0.0 | Claude Code |

**Cómo trabajar:** cada etapa va en **una ventana nueva de Claude Code**, abierta en la carpeta del repo. Pegás el prompt tal cual. Al final de cada etapa, Claude actualiza la sección **"Estado"** de `CLAUDE.md` y hace un commit. Así la ventana siguiente arranca sabiendo qué se hizo, aunque no tenga el contexto de la anterior.

**Regla de oro:** no pases a la etapa siguiente si la anterior no cumple sus criterios de aceptación. Si algo quedó a medias, pedile a Claude en esa misma ventana que lo cierre.

---

## Etapa 0 · Tarea tuya (antes de la Etapa 1) · ✅ HECHA

> ✅ Hecha el 15/12/2026: la carpeta está en `%USERPROFILE%\source\repos\ushuaia-outdoor-mcp` y el repo existe en GitHub (`ThomXII/ushuaia-outdoor-mcp`, rama `main`).

1. **Cerrá Claude Desktop** (Quit, no solo cerrar la ventana): si no, el `.exe` queda bloqueado.
2. Creá la carpeta `%USERPROFILE%\source\repos\ushuaia-outdoor-mcp`.
3. Mové **el contenido de la carpeta interna** `%USERPROFILE%\Downloads\UshuaiaOutdoorMcp\UshuaiaOutdoorMcp\` a la carpeta nueva. Dejá afuera `bin`, `obj`, `publish` y `.vs`, que se regeneran. **No muevas** la carpeta `Claude outputs` (tiene tus CVs, no es parte del proyecto).
4. En GitHub creá un repo **público** y **vacío** (sin README ni .gitignore) llamado `ushuaia-outdoor-mcp`.
5. Abrí Claude Code en `%USERPROFILE%\source\repos\ushuaia-outdoor-mcp` y pegá el prompt de la Etapa 1.

---

## Etapa 1 · Fundaciones: repo, estructura y portabilidad

```text
Contexto: este es Ushuaia Outdoor, un servidor MCP en C# / .NET 8 (leé CLAUDE.md antes de empezar). Lo acabo de mover desde Downloads a esta carpeta. El objetivo de todo el proyecto es convertirlo en una pieza de portfolio pública en GitHub para postularme a puestos de desarrollador .NET + IA. Esta es la Etapa 1 de 5; las siguientes se harán en otras ventanas, así que dejá todo documentado en CLAUDE.md.

Objetivo de esta etapa: que el proyecto sea un repo git limpio, con estructura profesional y sin rutas atadas a mi PC.

Tareas:
1. Reestructurá a este layout, actualizando el .slnx y las referencias:
   - src/UshuaiaOutdoorMcp/  (el proyecto actual: Program.cs, Tools/, Services/, Models/, Prompts/, Data/)
   - tests/UshuaiaOutdoorMcp.Tests/  (proyecto xUnit vacío por ahora, que referencia a src; con un test trivial que pase, para validar el armado)
   - En la raíz: UshuaiaOutdoorMcp.slnx, CLAUDE.md, README.md, .gitignore, .mcp.json, LICENSE
2. Reemplazá el .gitignore por uno estándar de .NET / Visual Studio (que siga ignorando bin/, obj/, publish/, .vs/, *.user).
3. Agregá LICENSE MIT a nombre de Thomas Williams, año 2026.
4. Hacé portable el .mcp.json: que no tenga rutas absolutas a mi usuario. Preferí "command": "dotnet" con args para correr el proyecto de src (evaluá si conviene --no-build y explicame el trade-off en una línea).
5. Claude Desktop sigue apuntando a la ruta vieja (%APPDATA%\Claude\claude_desktop_config.json). NO edites ese archivo: mostrame el bloque exacto que tengo que pegar con la ruta nueva al exe publicado (publish dentro de src/UshuaiaOutdoorMcp o donde lo dejes) y el comando de publish actualizado.
6. Verificá: dotnet build de la solución sin warnings nuevos, dotnet test en verde, y que el servidor arranque (por ejemplo, listá las tools con el MCP Inspector en modo CLI o con un initialize + tools/list por stdin). Las 5 tools y el prompt planificar_salida tienen que seguir apareciendo.
7. El repo ya existe en GitHub (ThomXII/ushuaia-outdoor-mcp) con remote origin y rama main: no hagas git init ni crees el repo; solo commits y push de los cambios de esta etapa.

Criterios de aceptación:
- La solución compila y los tests pasan desde la raíz con dotnet build / dotnet test.
- No hay ninguna ruta con "C:\Users\<usuario>" en archivos versionados (verificalo con un grep).
- bin/obj/publish/.vs no están en git.
- El código está en GitHub, en main.

Fuera de alcance: no cambies lógica, tools ni textos de las tools. No agregues tests reales todavía (eso es la Etapa 3).

Cierre: actualizá CLAUDE.md (secciones Estructura, Comandos y Estado con fecha de hoy; agregá una sección "Roadmap por etapas" con: Etapa 1 ✅, 2 robustez, 3 tests + CI, 4 resources MCP, 5 README + release). Commit "docs: update CLAUDE.md after stage 1" y push. Terminá con un resumen corto: qué hiciste y qué tengo que hacer yo a mano.
```

---

## Etapa 2 · Robustez y diseño testeable

```text
Contexto: Ushuaia Outdoor, servidor MCP en C# / .NET 8. Leé CLAUDE.md primero: ahí está el estado y el roadmap. Esta es la Etapa 2 de 5. Estoy aprendiendo MCP: cuando un cambio tenga que ver con cómo el modelo ve las tools o los errores, explicame el porqué en una o dos líneas.

Objetivo de esta etapa: que el servidor no falle feo, y que la lógica quede lista para testear sin red ni fechas reales.

Tareas:
1. Manejo de errores de Open-Meteo: hoy, si la API falla, el modelo ve un genérico "An error occurred invoking...". Capturá HttpRequestException, timeouts (TaskCanceledException que no venga del CancellationToken del llamador), respuestas 429/5xx y JSON inválido, y devolvé un mensaje claro y accionable en español para el modelo (por ejemplo, que el servicio de clima no respondió y que pruebe en unos minutos). Logueá el detalle técnico a stderr con ILogger. Decidí dónde centralizarlo (en el cliente o en un helper común para las tools) y justificá la decisión.
2. Pasá OpenMeteoClient a un typed HttpClient registrado con AddHttpClient, y agregá resiliencia con Microsoft.Extensions.Http.Resilience (handler estándar: reintentos con backoff + timeout). Mantené el timeout total razonable para que el modelo no quede esperando (≤ 20 s).
3. Reemplazá el Today estático de WeatherTools por TimeProvider inyectado (registrá TimeProvider.System en DI). La zona horaria de Ushuaia tiene que resolverse en un solo lugar. Verificá si en .NET 8 sobre Windows ya funciona el id IANA "America/Argentina/Ushuaia" y, si es así, simplificá el condicional.
4. Advertencias repetidas en evaluar_salida: hoy salen "91% prob. de precipitación", "92% prob. de precipitación", etc., una por hora. Agrupalas por tipo de condición mostrando el rango y las horas, por ejemplo "probabilidad de precipitación 91–95% (10:00–13:00)". Lo mismo para ráfagas y sensación térmica. Esta lógica tiene que vivir en ConditionsEvaluator (o una clase propia), no en la tool.
5. Validación de inputs en las tools: lat entre -90 y 90, lon entre -180 y 180, altura razonable, dias 1–14 (ya existe), fechas. Mensajes de error claros para el modelo.
6. Probá a mano con el MCP Inspector o con Claude Code (.mcp.json) que las 5 tools siguen respondiendo, y forzá un error de red (por ejemplo una BaseAddress inválida temporal) para ver el mensaje nuevo. Volvé la BaseAddress a la normal.

Criterios de aceptación:
- Con la red caída, cada tool de clima devuelve un mensaje en español entendible, nunca el error genérico.
- No queda DateTime.Now / DateTime.UtcNow / DateOnly estático en Tools ni Services: todo pasa por TimeProvider.
- evaluar_salida no repite la misma condición hora por hora.
- dotnet build sin warnings nuevos; dotnet test en verde.

Fuera de alcance: no escribas la suite de tests (Etapa 3), pero dejá todo inyectable para que sea fácil testear. No cambies los umbrales del semáforo.

Cierre: actualizá CLAUDE.md (Estado con fecha de hoy, Etapa 2 ✅, y borrá de "Próximos pasos" lo que quedó resuelto). Commits chicos con mensajes convencionales (feat:/fix:/refactor:) y push a main. Resumen corto al final.
```

---

## Etapa 3 · Tests unitarios + CI

```text
Contexto: Ushuaia Outdoor, servidor MCP en C# / .NET 8. Leé CLAUDE.md primero. Esta es la Etapa 3 de 5. Es un proyecto de portfolio: los tests tienen que ser legibles para alguien que revisa el repo (nombres que cuenten el comportamiento).

Objetivo de esta etapa: una suite de tests que corra sin red y un pipeline de CI en GitHub Actions con badge.

Tareas:
1. En tests/UshuaiaOutdoorMcp.Tests (xUnit), usando FluentAssertions o Shouldly (elegí uno y justificalo en una línea) y Microsoft.Extensions.TimeProvider.Testing (FakeTimeProvider):
   a. ConditionsEvaluator: cada umbral (ráfagas amarillo/rojo, penalidad en rutas expuestas, sensación térmica, lluvia por mm y por probabilidad, nieve); la ventana deslizante elige la de menos horas rojas, después menos amarillas, después la más temprana; el caso de menos horas de luz que la duración da ROJO con su advertencia; la advertencia de "terminarías cerca del atardecer"; la advertencia de datos aproximados; el agrupamiento de advertencias de la Etapa 2. Armá un builder de Forecast para no repetir arrays a mano.
   b. TrailRepository: filtro por tipo (case-insensitive), búsqueda por id exacto y por parte del nombre, ruta inexistente. Que el test cargue un trails.json de prueba propio, no el real (si hace falta, permití inyectar la ruta del archivo).
   c. OpenMeteoClient: con un HttpMessageHandler falso, que la URL lleve números con punto decimal aunque la cultura sea es-AR (forzá CultureInfo es-AR en el test), que incluya elevation solo cuando se pasa, y que deserialice un JSON de ejemplo guardado en tests/.../Fixtures/.
   d. Tools (al menos evaluar_salida y pronostico_ruta): con el cliente falso y FakeTimeProvider, que validen fecha inválida, fecha fuera de rango, ruta inexistente y error de red (el mensaje claro de la Etapa 2).
2. Ningún test puede salir a internet ni depender de la fecha real.
3. CI: .github/workflows/ci.yml que en push y pull_request a main haga restore, build (Release, warnings como errores si el código ya lo permite) y test en ubuntu-latest y windows-latest, publicando el resultado de los tests. Agregá el badge de CI arriba del README.md.
4. Medí la cobertura con coverlet (dotnet test --collect:"XPlat Code Coverage") y decime el porcentaje de Services/. Objetivo: ≥ 80% en Services/. No agregues servicios externos de cobertura.

Criterios de aceptación:
- dotnet test pasa local, sin red (probalo desactivando la red o confiando en que todo está fakeado, y explicame cómo lo verificaste).
- El workflow corre en verde en GitHub en ambos sistemas operativos (pusheá y revisá con gh run watch si gh está disponible; si no, decime dónde mirar).
- Cobertura de Services/ ≥ 80%.

Fuera de alcance: no cambies comportamiento. Si un test revela un bug, frená, contámelo y proponé el arreglo antes de tocar código de producción.

Cierre: actualizá CLAUDE.md (Estado, Etapa 3 ✅, comando de tests y de cobertura). Commits convencionales (test:, ci:) y push. Resumen corto al final con la cobertura.
```

---

## Etapa 4 · MCP completo: resources y catálogo validado

```text
Contexto: Ushuaia Outdoor, servidor MCP en C# / .NET 8 con el SDK ModelContextProtocol. Leé CLAUDE.md primero. Esta es la Etapa 4 de 5. Estoy aprendiendo MCP: explicame en 3–4 líneas la diferencia práctica entre tools, prompts y resources aplicada a este proyecto, antes de implementar.

Objetivo de esta etapa: que el servidor muestre las tres primitivas de MCP (tools, prompts y resources) bien usadas, y que el catálogo de rutas no pueda cargarse roto.

Tareas:
1. Resources: exponé cada ruta como resource con una URI propia (por ejemplo trail://laguna-esmeralda), usando resource templates del SDK, más un resource con el catálogo completo (trail://catalog). Contenido en Markdown legible (ficha de ruta: datos, notas, advertencia si es aproximada). Registralo en Program.cs. Revisá la versión instalada del SDK y su documentación antes de elegir los atributos/APIs (no asumas nombres de memoria).
2. Validación del catálogo al iniciar: si trails.json tiene ids duplicados, coordenadas fuera de rango, tipo desconocido (solo trekking/running/montanismo), distancia o duración ≤ 0, o maxElevation < 0, el servidor tiene que loguear a stderr qué ruta y qué campo fallan y no arrancar (fail fast con mensaje claro). Usá un validador propio simple o DataAnnotations; justificá.
3. Agregá un tipo enum o constantes para Type y Difficulty en lugar de strings sueltos, sin romper el JSON existente.
4. Tests: sumá tests para los resources (que listen y lean bien) y para cada regla de validación del catálogo. Todo sin red.
5. Verificá con el MCP Inspector que aparecen tools, prompts y resources, y que leer trail://cerro-guanaco devuelve la ficha.

Criterios de aceptación:
- resources/list y resources/read funcionan (verificado con Inspector o por stdin).
- Un trails.json con un error hace que el servidor no arranque y diga exactamente qué está mal.
- dotnet test en verde y CI en verde en GitHub.

Fuera de alcance: no agregues mareas, historial de salidas ni GPX (quedan como roadmap). No toques los datos de las rutas: los verifico yo a mano.

Cierre: actualizá CLAUDE.md (Estructura, Estado, Etapa 4 ✅). Commits convencionales y push. Resumen corto al final.
```

---

## Tarea tuya (entre la Etapa 4 y la 5)

1. **Datos de las rutas:** corregí en `src/.../Data/trails.json` la distancia, el desnivel, la altura máxima y las coordenadas de cada ruta, usando tu conocimiento o un track de Wikiloc o Strava. Las que confirmes, pasalas a `"approximate": false`. Si querés, sumá rutas.
2. **GIF de demo (20–30 s):** en Claude Desktop, preguntá algo como *"¿Conviene subir al Cerro Guanaco este sábado? ¿A qué hora salgo?"* y grabá la pantalla mientras responde usando las tools (con ScreenToGif o la Xbox Game Bar + un conversor). Guardalo como `docs/demo.gif`.
3. Hacé commit de las dos cosas y pusheá.

---

## Etapa 5 · README final y release v1.0.0

```text
Contexto: Ushuaia Outdoor, servidor MCP en C# / .NET 8. Leé CLAUDE.md primero. Esta es la Etapa 5 de 5 (la última). El repo es mi pieza de portfolio para puestos de desarrollador .NET + IA, remotos y en Argentina/España. El README es lo primero que ve un recruiter o un dev que revisa mi GitHub: tiene que entenderse en 20 segundos y convencer en 2 minutos.

Objetivo de esta etapa: documentación final y primera release.

Tareas:
1. Escribí README.md en INGLÉS (es el principal) y README.es.md en ESPAÑOL con el mismo contenido, con links cruzados arriba de cada uno. Estructura:
   a. Título + una línea que diga qué es + badges (CI, .NET 8, licencia MIT).
   b. docs/demo.gif embebido (si no existe todavía, dejá el lugar con un comentario HTML y avisame).
   c. "What it does": 3–4 bullets orientados al usuario final (planificar salidas de montaña en Ushuaia con IA: catálogo de rutas, pronóstico ajustado a la altura, semáforo con la mejor ventana horaria).
   d. "How it works": diagrama Mermaid del flujo Usuario → Claude → servidor MCP (stdio) → Tools/Resources/Prompts → Services → Open-Meteo / trails.json; y una explicación breve de cómo decide el semáforo (umbrales y ventana deslizante), sin copiar el código.
   e. Tabla de capacidades MCP: cada tool, el prompt y los resources, con qué hace y un ejemplo de pregunta que la dispara.
   f. "Getting started": requisitos, build, cómo probar con MCP Inspector, cómo conectarlo a Claude Desktop (bloque JSON con ruta de ejemplo genérica, no la mía) y a Claude Code (.mcp.json).
   g. "Testing": cómo correr los tests y la cobertura actual de Services/ (medila de nuevo, no la inventes).
   h. "Design decisions": stdout reservado al protocolo y logs a stderr; todas las tools de solo lectura; errores de red traducidos para el modelo; TimeProvider para testear fechas; validación fail-fast del catálogo; por qué Open-Meteo (gratis, sin API key, ajuste por altura).
   i. "Project structure" (árbol corto), "Roadmap" (mareas del Canal Beagle, historial de salidas, importar GPX) y "Disclaimer" de seguridad (es orientativo, avisar el itinerario, consultar fuentes oficiales).
   j. Autor con links a mi LinkedIn (linkedin.com/in/thomaswilliamss) y GitHub (github.com/ThomXII).
   Reglas: nada de promesas que el código no cumpla; verificá cada afirmación contra el código y los tests. Si algún dato de las rutas sigue como aproximado, decilo.
2. Revisá que la "About" del repo tenga sentido y proponeme (no lo apliques sin preguntar) una descripción corta y 5–8 topics para GitHub (por ejemplo mcp, model-context-protocol, dotnet, csharp, claude, ai-tools).
3. Release: agregá .github/workflows/release.yml que, al pushear un tag v*, publique un ejecutable self-contained win-x64 (y linux-x64) y lo adjunte a una GitHub Release con notas generadas. Creá el tag v1.0.0 y verificá que la release salga.
4. Actualizá CLAUDE.md: Estado final con fecha, todas las etapas ✅, y deja como "Próximos pasos" el roadmap.

Criterios de aceptación:
- README.md (inglés) y README.es.md se ven bien en GitHub: el Mermaid renderiza, los badges funcionan y no hay links rotos.
- La release v1.0.0 existe en GitHub con los binarios adjuntos.
- CI en verde.

Cierre: commits convencionales (docs:, ci:, chore(release):) y push. Terminá con: el link al repo, el link a la release, y un texto de 2–3 líneas que pueda usar en el CV y en LinkedIn para describir el proyecto (en español y en inglés).
```

---

## Después de la Etapa 5

- Pasame el link del repo y actualizo el portfolio y el CV para que apunten ahí.
- Con este proyecto cerrado, arrancamos el **Job Matcher** (el MCP para buscar y puntuar ofertas de empleo) con el mismo método de etapas.
