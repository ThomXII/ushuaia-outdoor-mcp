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
  - `Program.cs` → Host + DI + `AddMcpServer().WithStdioServerTransport().WithToolsFromAssembly().WithPromptsFromAssembly()`
  - `Tools/TrailTools.cs` → `listar_rutas`, `detalle_ruta`
  - `Tools/WeatherTools.cs` → `pronostico_ruta`, `evaluar_salida`, `pronostico_por_hora`
  - `Prompts/OutingPrompts.cs` → prompt `planificar_salida` (`[McpServerPromptType]`)
  - `Services/OpenMeteoClient.cs` → cliente HTTP + modelos de respuesta (arrays paralelos por variable)
  - `Services/ConditionsEvaluator.cs` → lógica del semáforo (umbrales de ráfagas, sensación térmica, lluvia, nieve; ventana deslizante dentro de las horas de luz)
  - `Services/TrailRepository.cs` → lee `Data/trails.json` desde `AppContext.BaseDirectory` (el csproj lo copia al output)
  - `Models/Trail.cs` → modelo de ruta
  - `Data/trails.json` → 6 rutas, **datos aproximados** (`approximate: true`) pendientes de verificar por Thomas
- `tests/UshuaiaOutdoorMcp.Tests/` → xUnit (v2) con `ProjectReference` a src. Por ahora solo `SmokeTests.cs` (test trivial de armado);
  los tests reales llegan en la Etapa 3.
- Raíz: `UshuaiaOutdoorMcp.slnx`, `CLAUDE.md`, `README.md`, `.gitignore` (template estándar de `dotnet new gitignore`),
  `.mcp.json`, `LICENSE` (MIT, Thomas Williams 2026). `docs/PLAN.md`, `docs/plan-estado.md` y `.claude/` son del orquestador de etapas.

## Comandos (desde la raíz del repo)
- Compilar: `dotnet build` (compila la solución: src + tests)
- Tests: `dotnet test`
- Publicar (para Claude Desktop): `dotnet publish src/UshuaiaOutdoorMcp -c Release -o publish` → `publish\UshuaiaOutdoorMcp.exe`
  (`publish/` está en `.gitignore`).
- Inspector (en PowerShell, no en la PM Console): `npx -y @modelcontextprotocol/inspector dotnet run --project src/UshuaiaOutdoorMcp`
- Smoke test sin Inspector: mandar por stdin `initialize`, `notifications/initialized`, `tools/list`, `prompts/list` (JSON-RPC, una línea
  por mensaje) a `dotnet run --project src/UshuaiaOutdoorMcp/UshuaiaOutdoorMcp.csproj` y leer stdout.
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
- Zona horaria: Open-Meteo con `America/Argentina/Ushuaia`; en .NET se usa `Argentina Standard Time` en Windows.
- Paquete: `ModelContextProtocol` 2.2.0 (+ `Microsoft.Extensions.Hosting`).
- Si Claude Desktop tiene el servidor abierto, el exe queda bloqueado: cerrar Claude Desktop (Quit) antes de recompilar.

## Estado (2026-12-15)
- **Etapa 1 completa.** Layout `src/` + `tests/`, `.slnx` actualizado, `.mcp.json` portable, LICENSE MIT, `.gitignore` estándar.
  `dotnet build` sin warnings, `dotnet test` en verde (1 smoke test), y el servidor responde `tools/list` (las 5 tools) y
  `prompts/list` (`planificar_salida`) por stdio.
- Repo público: https://github.com/ThomXII/ushuaia-outdoor-mcp (rama `main`). Ubicación local: `%USERPROFILE%\source\repos\ushuaia-outdoor-mcp`.
- Ningún archivo de código/config versionado tiene rutas absolutas al usuario. Excepción conocida: `docs/PLAN.md` (archivo del
  orquestador, no se toca desde las etapas) menciona rutas de la PC de Thomas en la Etapa 0.
- Las 5 tools verificadas con red real (Open-Meteo). Prompt `planificar_salida` verificado con `prompts/list` / `prompts/get`.
- Claude Desktop (`%APPDATA%\Claude\claude_desktop_config.json`) debe apuntar a `<repo>\publish\UshuaiaOutdoorMcp.exe`
  (tarea manual de Thomas tras la Etapa 1; antes apuntaba a la carpeta vieja en Downloads). Claude Code (`.mcp.json`) usa
  `dotnet run` (build Debug en `src/UshuaiaOutdoorMcp/bin`), así compilar en Debug no choca con Desktop.
  Para que Desktop tome cambios: Quit → `dotnet publish src/UshuaiaOutdoorMcp -c Release -o publish` → abrir.
- Mejora pendiente: `evaluar_salida` repite advertencias por hora ("91% prob…", "92% prob…"); agruparlas.

## Roadmap por etapas
Plan detallado en `docs/PLAN.md` (una ventana de Claude Code por etapa; cada etapa actualiza "Estado" y este roadmap).
1. ✅ **Fundaciones**: repo git, layout `src/`+`tests/`, `.mcp.json` portable, LICENSE MIT, `.gitignore` (2026-12-15).
2. ⏳ **Robustez**: manejo de errores de Open-Meteo (HttpRequestException, timeouts, 429/5xx, JSON inválido) con mensajes claros, y diseño testeable (sin red ni fechas reales).
3. ⏳ **Tests + CI**: tests reales (xUnit) y GitHub Actions.
4. ⏳ **Resources MCP**: ficha de ruta como *resource*.
5. ⏳ **README + release**: README final (inglés + español), diagrama, release v1.0.0.

## Próximos pasos sugeridos
1. ~~Verificar las tools de clima con datos reales.~~ Hecho.
2. Manejo de errores: si Open-Meteo falla hoy el cliente ve un genérico "An error occurred invoking...".
   Capturar `HttpRequestException`/timeout y devolver un mensaje claro.
3. Thomas corrige `trails.json` con datos reales (distancias, desnivel, coordenadas) y agrega rutas.
4. Sumar un MCP *resource* (ficha de ruta). El *prompt* "planificar salida" ya está.
5. Ideas: mareas del Canal Beagle, historial de salidas, importar GPX.

## Proyecto 5 (siguiente, para portfolio)
App Blazor + servidor MCP: Claude puede manipular un dashboard Blazor (agregar gráficos, filtrar, cambiar vistas)
vía tools MCP. Pensado como pieza de portfolio para puestos "dev .NET + IA": repo público, README en inglés,
foco en buen diseño de tools y seguridad (solo lectura por defecto, validación de inputs, confirmación en acciones destructivas).
