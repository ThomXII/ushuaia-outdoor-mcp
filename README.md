# Ushuaia Outdoor MCP 🏔️

[![CI](https://github.com/ThomXII/ushuaia-outdoor-mcp/actions/workflows/ci.yml/badge.svg?branch=main)](https://github.com/ThomXII/ushuaia-outdoor-mcp/actions/workflows/ci.yml)

Servidor MCP en C# / .NET que le da a Claude información para planificar salidas de **trekking, running y montañismo** en Ushuaia: un catálogo de rutas y un pronóstico ajustado a la altura de cada ruta, más un "semáforo" que recomienda el mejor horario para salir.

Los datos del clima vienen de [Open-Meteo](https://open-meteo.com), que es gratis y no necesita API key.

## Qué puede hacer Claude con este servidor

| Tool | Qué hace |
|---|---|
| `listar_rutas` | Lista las rutas del catálogo (se puede filtrar por tipo) |
| `detalle_ruta` | Muestra la ficha completa de una ruta |
| `pronostico_ruta` | Pronóstico día por día a la altura máxima de la ruta |
| `evaluar_salida` | Da un semáforo VERDE/AMARILLO/ROJO y la mejor ventana horaria de un día |
| `pronostico_por_hora` | Pronóstico hora por hora para cualquier coordenada |

Ejemplos de preguntas:

- *"¿Qué día de esta semana conviene subir al Cerro Guanaco?"*
- *"Quiero correr 10 km mañana a la mañana, ¿a qué hora hay menos viento en la costanera?"*
- *"Dame una ruta fácil para el sábado que no tenga mucho viento."*

## Estructura

```
src/UshuaiaOutdoorMcp/
  Program.cs                      → arma el host, registra servicios y el servidor MCP
  Tools/TrailTools.cs             → tools del catálogo de rutas
  Tools/WeatherTools.cs           → tools de clima y evaluación
  Prompts/OutingPrompts.cs        → prompt "planificar_salida"
  Services/OpenMeteoClient.cs     → cliente HTTP de Open-Meteo y modelos de la respuesta
  Services/ConditionsEvaluator.cs → lógica del semáforo (umbrales de viento, frío y lluvia)
  Services/TrailRepository.cs     → lee Data/trails.json
  Data/trails.json                → catálogo de rutas (editalo vos)
tests/UshuaiaOutdoorMcp.Tests/    → tests xUnit
```

## Cómo correrlo

Requisitos: .NET 8 SDK o superior.

```bash
dotnet build
dotnet test                      # sin red: Open-Meteo y el reloj están fakeados
./scripts/coverage.ps1           # cobertura por carpeta (coverlet, PowerShell)
```

### 1. Probarlo con MCP Inspector (recomendado al principio)

Es una interfaz web para llamar a las tools a mano y ver qué devuelven. Requiere Node.js.

```bash
npx -y @modelcontextprotocol/inspector dotnet run --project src/UshuaiaOutdoorMcp
```

### 2. Conectarlo a Claude Desktop

Primero publicá el ejecutable (desde la raíz del repo; queda en `publish/`):

```bash
dotnet publish src/UshuaiaOutdoorMcp -c Release -o publish
```

Después, en Claude Desktop, andá a **Settings → Developer → Edit Config** y agregá el servidor al archivo `claude_desktop_config.json`:

```json
{
  "mcpServers": {
    "ushuaia-outdoor": {
      "command": "C:\\ruta\\a\\ushuaia-outdoor-mcp\\publish\\UshuaiaOutdoorMcp.exe"
    }
  }
}
```

Reiniciá Claude Desktop. Las tools aparecen en el menú de herramientas del chat.

## Notas

- **Los datos de las rutas son aproximados** (`"approximate": true`). Corregí distancia, desnivel y coordenadas con tu conocimiento local o con un track GPS, y después cambiá el campo a `false`.
- Los umbrales del semáforo están en `ConditionsEvaluator.cs` y son orientativos.
- El semáforo es una ayuda, no reemplaza el criterio propio: avisá siempre tu itinerario y consultá las fuentes oficiales.
- **Todas las tools son de solo lectura** (`ReadOnly = true`): el servidor no modifica nada.

## Ideas para seguir

- Agregar las mareas del Canal Beagle y la hora de salida de la luna.
- Agregar un *resource* MCP con la ficha de cada ruta y un *prompt* "planificar salida".
- Guardar un historial de tus salidas (fecha, ruta, tiempo real) para comparar con lo estimado.
- Subir rutas desde un archivo GPX.
