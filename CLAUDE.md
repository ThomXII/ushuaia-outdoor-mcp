# Ushuaia Outdoor MCP

Servidor MCP en C# / .NET 8 para planificar salidas de trekking, running y montañismo en Ushuaia.
Expone un catálogo de rutas y un pronóstico ajustado a la altura de cada ruta (Open-Meteo, sin API key),
más un "semáforo" VERDE/AMARILLO/ROJO con la mejor ventana horaria para salir.

## Sobre el usuario y cómo trabajar
- Responder en español rioplatense. Thomas es dev .NET/Blazor (C# avanzado) y está **aprendiendo MCP**:
  explicá brevemente el porqué de cada cambio relacionado con MCP, sin sobreexplicar C#.
- Es un proyecto personal de aprendizaje. Después viene el "proyecto 5" (ver abajo) para el portfolio.
- Entorno: Windows, Visual Studio + terminal. La Package Manager Console de VS NO es interactiva:
  para comandos que preguntan algo (npx) usar PowerShell/Terminal o agregar `-y`.

## Estructura
Layout de la solución (`UshuaiaOutdoorMcp.slnx` en la raíz, con carpetas `/src/` y `/tests/`):
- `src/UshuaiaOutdoorMcp/` → el servidor MCP (namespace raíz `UshuaiaOutdoor`)
  - `Program.cs` → Host + DI (`TimeProvider.System`, typed `HttpClient` con `AddStandardResilienceHandler`) +
    `AddMcpServer().WithStdioServerTransport().WithToolsFromAssembly().WithPromptsFromAssembly().WithRequestFilters(...)`
  - `Tools/TrailTools.cs` → `listar_rutas`, `detalle_ruta`
  - `Tools/WeatherTools.cs` → `pronostico_ruta`, `evaluar_salida`, `pronostico_por_hora`
  - `Tools/ToolInput.cs` → validación de argumentos (ruta, fecha, dias, lat/lon, altura); tira `McpException` con mensaje claro
  - `Tools/ToolErrorFilter.cs` → filtro de `tools/call`: `McpException` → resultado `isError = true` con el mensaje limpio
  - `Prompts/OutingPrompts.cs` → prompt `planificar_salida` (`[McpServerPromptType]`)
  - `Services/OpenMeteoClient.cs` → typed HttpClient + modelos de respuesta (arrays paralelos por variable). Traduce todo error de
    Open-Meteo (red, timeout, 429/5xx, 4xx, JSON inválido) a `WeatherServiceException` (hereda de `McpException`) y loguea el detalle
  - `Services/ConditionsEvaluator.cs` → lógica del semáforo (umbrales de ráfagas, sensación térmica, lluvia, nieve; ventana deslizante
    dentro de las horas de luz). Cada hora guarda `Condition(Kind, Level, Value)` estructuradas
  - `Services/WarningGrouper.cs` → agrupa las condiciones por tipo: "probabilidad de precipitación 74–100% (15:00–21:00)"
  - `Services/UshuaiaTime.cs` → único lugar con la zona horaria (`America/Argentina/Ushuaia`) y `clock.GetTodayInUshuaia()`
  - `Services/TrailRepository.cs` → lee `Data/trails.json` desde `AppContext.BaseDirectory` (el csproj lo copia al output).
    Constructor `TrailRepository(string path)` para que los tests carguen su propio catálogo (DI usa el sin parámetros)
  - `Models/Trail.cs` → modelo de ruta
  - `Data/trails.json` → 6 rutas, **datos aproximados** (`approximate: true`) pendientes de verificar por Thomas
- `tests/UshuaiaOutdoorMcp.Tests/` → xUnit (v2) + Shouldly + FakeTimeProvider, con `ProjectReference` a src. 169 tests, **sin red ni fecha real**:
  - `TestSupport/ForecastBuilder.cs` → arma un `Forecast` de un día ("calmo" por defecto) con `.At(14, gusts: 50)` / `.Between(6, 9, ...)`
  - `TestSupport/FakeOpenMeteo.cs` → `HttpMessageHandler` en memoria (anota los requests; BaseAddress `.invalid`); `CreateClient()` da el
    `OpenMeteoClient` real conectado a él. `ToolTestContext` junta catálogo de prueba + Open-Meteo falso + reloj fijo (2026-12-15 10:00 Ushuaia)
  - `TestSupport/CultureScope.cs` → fuerza es-AR donde el texto tiene decimales (CI corre con otra cultura)
  - `Fixtures/open-meteo-laguna-esmeralda-2026-12-15.json` (respuesta real guardada) y `Fixtures/trails.test.json` (4 rutas propias)
  - `Services/` (umbrales, ventana deslizante, agrupamiento, repo, cliente HTTP, zona horaria), `Tools/` (las 5 tools, validación,
    `ToolErrorFilter`), `Prompts/`
- `.github/workflows/ci.yml` → CI en ubuntu-latest y windows-latest: restore, build Release con warnings como errores, tests (en Linux
  dentro de un network namespace sin red: `unshare --net`), resumen de tests (GitHubActionsTestLogger), artefactos trx + cobertura,
  y falla si `Services/` baja del 80 % de cobertura.
- `scripts/coverage.ps1` → corre los tests con coverlet y muestra % de líneas por carpeta (`-MinServices 80` para exigir mínimo).
- Raíz: `UshuaiaOutdoorMcp.slnx`, `CLAUDE.md`, `README.md` (con badge de CI), `.gitignore` (template estándar de `dotnet new gitignore`),
  `.mcp.json`, `LICENSE` (MIT, Thomas Williams 2026). `docs/PLAN.md`, `docs/plan-estado.md` y `.claude/` son del orquestador de etapas.

## Comandos (desde la raíz del repo)
- Compilar: `dotnet build` (compila la solución: src + tests)
- Tests: `dotnet test` (no sale a internet ni lee la fecha real; ~1 s)
- Cobertura: `./scripts/coverage.ps1` (PowerShell 5.1 o 7; tabla por carpeta) o a mano
  `dotnet test --collect:"XPlat Code Coverage"` → `TestResults/<guid>/coverage.cobertura.xml` (`TestResults/` está en `.gitignore`).
- CI: https://github.com/ThomXII/ushuaia-outdoor-mcp/actions (`gh run list`, `gh run watch`)
- Publicar (para Claude Desktop): `dotnet publish src/UshuaiaOutdoorMcp -c Release -o publish` → `publish\UshuaiaOutdoorMcp.exe`
  (`publish/` está en `.gitignore`).
- Inspector (en PowerShell, no en la PM Console): `npx -y @modelcontextprotocol/inspector dotnet run --project src/UshuaiaOutdoorMcp`
- Smoke test sin Inspector: mandar por stdin `initialize`, `notifications/initialized`, `tools/list`, `prompts/list` (JSON-RPC, una línea
  por mensaje) a `dotnet run --project src/UshuaiaOutdoorMcp/UshuaiaOutdoorMcp.csproj` y leer stdout.
- Simular Open-Meteo caído (sin tocar código): variable de entorno `OpenMeteo__BaseUrl=https://no-existe.invalid/` al lanzar el
  servidor (pisa `OpenMeteo:BaseUrl`; default `https://api.open-meteo.com/`). Las tools de clima devuelven el mensaje claro con `isError`.
- Probar desde Claude Code: `.mcp.json` es portable (sin rutas absolutas):
  `"command": "dotnet"`, `"args": ["run", "--project", "src/UshuaiaOutdoorMcp/UshuaiaOutdoorMcp.csproj"]` (ruta relativa a la raíz del repo).
  Sin `--no-build` a propósito: arranca unos segundos más lento, pero siempre corre el código actual (con `--no-build` correría el
  último build, o fallaría si nunca se compiló). `/mcp` muestra el estado.

## Convenciones y gotchas
- **stdout es el canal del protocolo MCP.** Nunca `Console.WriteLine`; logs solo a stderr (ya configurado).
  Por eso al ejecutar el exe "a mano" la consola queda vacía: está esperando JSON-RPC por stdin. Es normal.
- Tools: clases `static` con `[McpServerToolType]`; métodos con `[McpServerTool(Name = "...", ReadOnly = true)]`
  y `[Description]` en español. Los servicios registrados en DI se inyectan como parámetros del método;
  los parámetros con `[Description]` los completa el modelo. Devuelven `string` compacto (texto legible para el LLM).
- Números en URLs con `CultureInfo.InvariantCulture` (la PC está en es-AR: coma decimal). Fechas `yyyy-MM-dd` con `TryParseExact`.
- Zona horaria: `America/Argentina/Ushuaia` en todos lados (`UshuaiaTime`). .NET 8 en Windows acepta el id IANA vía ICU
  (verificado: lo mapea a `Argentina Standard Time`), así que no hay condicional por SO.
- Fechas: nunca `DateTime.Now`/`UtcNow`. Las tools reciben `TimeProvider clock` (inyectado) y usan `clock.GetTodayInUshuaia()`.
- Errores en tools: errores esperables (input inválido, clima caído) → tirar `McpException` con mensaje en español que diga qué
  hacer; `ToolErrorFilter` lo devuelve como `isError = true`. Cualquier otra excepción llega como el genérico del SDK (a propósito:
  no filtra detalles internos). El detalle técnico va a stderr con `ILogger`.
- Resiliencia Open-Meteo: 2 reintentos con backoff, 8 s por intento, **20 s total** (no subir: el modelo queda esperando).
- Paquetes: `ModelContextProtocol` 2.2.0, `Microsoft.Extensions.Hosting` 8.0.1, `Microsoft.Extensions.Http.Resilience` 8.10.0.
  Tests: xUnit 2.9.3, Shouldly 4.3.0 (licencia libre; FluentAssertions 8 pasó a licencia comercial), `Microsoft.Extensions.TimeProvider.Testing`
  8.10.0, coverlet.collector, GitHubActionsTestLogger.
- Tests: nombres en inglés que cuentan el comportamiento (`Gusts_turn_yellow_from_45_and_red_from_70_kmh_on_a_sheltered_trail`).
  Nunca `new HttpClient()` sin `FakeOpenMeteo`, nunca `TimeProvider.System`, nunca el `Data/trails.json` real (salvo el test que
  verifica que se copia al output). Si un texto tiene decimales, `using var _ = CultureScope.Argentina();`.
- Si Claude Desktop tiene el servidor abierto, el exe queda bloqueado: cerrar Claude Desktop (Quit) antes de recompilar.

## Estado (2026-12-15)
- **Etapa 3 completa.** 169 tests xUnit sin red (Open-Meteo fakeado con un `HttpMessageHandler`, reloj con `FakeTimeProvider`).
  Cobertura de líneas: `Services/` 99,5–99,6 % (la única línea sin cubrir es el `_ =>` inalcanzable de `WarningGrouper.Describe`),
  `Tools/` y `Prompts/` 100 %. CI en verde en Ubuntu y Windows; en Ubuntu los tests corren en un namespace sin red (el log muestra
  `curl: Could not resolve host` antes de correrlos). Se verificó con mutaciones (cambiar umbrales, el desempate de ventanas, los 45 min
  antes del amanecer, el aviso de atardecer) que los tests fallan. No hubo cambios de comportamiento.
- **Etapa 2 completa.** Errores de Open-Meteo con mensajes claros en español (`isError = true`) en las 3 tools de clima, verificado
  con host inexistente, IP no ruteable (timeout total 20 s), y un servidor falso local devolviendo 503, 429, 400, JSON roto y HTML.
  Typed HttpClient + resiliencia estándar. `TimeProvider` inyectado (sin `DateTime.Now` en Tools/Services). Advertencias de
  `evaluar_salida` agrupadas por condición. Validación de inputs en todas las tools. `dotnet build` sin warnings, `dotnet test` en verde.
- **Etapa 1 completa.** Layout `src/` + `tests/`, `.slnx` actualizado, `.mcp.json` portable, LICENSE MIT, `.gitignore` estándar.
- Repo público: https://github.com/ThomXII/ushuaia-outdoor-mcp (rama `main`). Ubicación local: `%USERPROFILE%\source\repos\ushuaia-outdoor-mcp`.
- Ningún archivo de código/config versionado tiene rutas absolutas al usuario. Excepción conocida: `docs/PLAN.md` (archivo del
  orquestador, no se toca desde las etapas) menciona rutas de la PC de Thomas en la Etapa 0.
- Las 5 tools verificadas con red real (Open-Meteo). Prompt `planificar_salida` verificado con `prompts/list` / `prompts/get`.
- Claude Desktop (`%APPDATA%\Claude\claude_desktop_config.json`) debe apuntar a `<repo>\publish\UshuaiaOutdoorMcp.exe`.
  Claude Code (`.mcp.json`) usa `dotnet run` (build Debug en `src/UshuaiaOutdoorMcp/bin`), así compilar en Debug no choca con Desktop.
  Para que Desktop tome cambios: Quit → `dotnet publish src/UshuaiaOutdoorMcp -c Release -o publish` → abrir.

## Roadmap por etapas
Plan detallado en `docs/PLAN.md` (una ventana de Claude Code por etapa; cada etapa actualiza "Estado" y este roadmap).
1. ✅ **Fundaciones**: repo git, layout `src/`+`tests/`, `.mcp.json` portable, LICENSE MIT, `.gitignore` (2026-12-15).
2. ✅ **Robustez**: manejo de errores de Open-Meteo (HttpRequestException, timeouts, 429/5xx, JSON inválido) con mensajes claros, y diseño testeable (sin red ni fechas reales) (2026-12-15).
3. ✅ **Tests + CI**: suite xUnit sin red, GitHub Actions en Ubuntu + Windows con badge y piso de cobertura 80 % en `Services/` (2026-12-15).
4. ⏳ **Resources MCP**: ficha de ruta como *resource*.
5. ⏳ **README + release**: README final (inglés + español), diagrama, release v1.0.0.

## Próximos pasos sugeridos
1. Thomas corrige `trails.json` con datos reales (distancias, desnivel, coordenadas) y agrega rutas.
2. Sumar un MCP *resource* (ficha de ruta). El *prompt* "planificar salida" ya está.
3. `evaluar_salida` para HOY puede proponer una ventana que ya pasó (no descarta las horas anteriores a "ahora").
   Con `TimeProvider` ya inyectado es fácil: pasarle la hora actual a `ConditionsEvaluator.Evaluate`.
4. `TrailRepository.Find` es sensible a acentos: "tempanos" no encuentra "Témpanos" (sí por id `laguna-tempanos`).
5. Ideas: mareas del Canal Beagle, historial de salidas, importar GPX.

## Proyecto 5 (siguiente, para portfolio)
App Blazor + servidor MCP: Claude puede manipular un dashboard Blazor (agregar gráficos, filtrar, cambiar vistas)
vía tools MCP. Pensado como pieza de portfolio para puestos "dev .NET + IA": repo público, README en inglés,
foco en buen diseño de tools y seguridad (solo lectura por defecto, validación de inputs, confirmación en acciones destructivas).
