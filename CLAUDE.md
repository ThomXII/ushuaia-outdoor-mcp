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
- `Program.cs` → Host + DI + `AddMcpServer().WithStdioServerTransport().WithToolsFromAssembly()`
- `Tools/TrailTools.cs` → `listar_rutas`, `detalle_ruta`
- `Tools/WeatherTools.cs` → `pronostico_ruta`, `evaluar_salida`, `pronostico_por_hora`
- `Prompts/OutingPrompts.cs` → prompt `planificar_salida` (`[McpServerPromptType]`, registrado con `WithPromptsFromAssembly()`)
- `Services/OpenMeteoClient.cs` → cliente HTTP + modelos de respuesta (arrays paralelos por variable)
- `Services/ConditionsEvaluator.cs` → lógica del semáforo (umbrales de ráfagas, sensación térmica, lluvia, nieve; ventana deslizante dentro de las horas de luz)
- `Services/TrailRepository.cs` → lee `Data/trails.json` (copiado al output)
- `Data/trails.json` → 6 rutas, **datos aproximados** (`approximate: true`) pendientes de verificar por Thomas

## Comandos
- Compilar: `dotnet build`
- Publicar: `dotnet publish -c Release -o publish`
- Inspector (en PowerShell, no en la PM Console): `npx -y @modelcontextprotocol/inspector dotnet run --project .`
- Probar desde Claude Code: este repo tiene un `.mcp.json` portable (sin rutas absolutas):
  `"command": "dotnet"`, `"args": ["run", "--project", "UshuaiaOutdoorMcp.csproj"]`.
  Claude Code lo levanta con `dotnet run` desde la raíz del repo (`/mcp` muestra el estado). Así podés llamar a las tools directamente.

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
- Ubicación definitiva: `C:\Users\<usuario>\source\repos\ushuaia-outdoor-mcp`, versionado con git y publicado como repo
  público en https://github.com/ThomXII/ushuaia-outdoor-mcp (rama `main`, licencia MIT). Movido desde Downloads el 2026-12-15.
- Las 5 tools verificadas con red real (Open-Meteo). Prompt `planificar_salida` agregado (`Prompts/OutingPrompts.cs`)
  y verificado con `prompts/list` / `prompts/get`.
- Claude Desktop (`%APPDATA%\Claude\claude_desktop_config.json`, backup en `claude_desktop_config.backup.json`)
  apunta a `publish\UshuaiaOutdoorMcp.exe`; Claude Code (`.mcp.json`) usa `dotnet run` (build Debug). Así compilar en Debug
  no choca con Desktop. Para que Desktop tome cambios: Quit → `dotnet publish -c Release -o publish` → abrir.
- Mejora pendiente: `evaluar_salida` repite advertencias por hora ("91% prob…", "92% prob…"); agruparlas.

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
