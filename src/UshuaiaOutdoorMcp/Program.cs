using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using UshuaiaOutdoor.Services;

var builder = Host.CreateApplicationBuilder(args);

// IMPORTANTE: en un servidor MCP por stdio, la salida estándar (stdout) es el canal
// del protocolo. Todo log tiene que ir a stderr, si no, rompe la comunicación.
builder.Logging.AddConsole(o => o.LogToStandardErrorThreshold = LogLevel.Trace);

// Servicios propios (se inyectan como parámetros en los métodos de las tools)
builder.Services.AddSingleton(new HttpClient
{
    BaseAddress = new Uri("https://api.open-meteo.com/"),
    Timeout = TimeSpan.FromSeconds(15)
});
builder.Services.AddSingleton<OpenMeteoClient>();
// Reloj inyectable: las tools nunca leen DateTime.Now (en los tests se reemplaza por FakeTimeProvider).
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<TrailRepository>();
builder.Services.AddSingleton<ConditionsEvaluator>();

// Servidor MCP: transporte stdio + todas las clases marcadas con [McpServerToolType] / [McpServerPromptType]
builder.Services
    .AddMcpServer()
    .WithStdioServerTransport()
    .WithToolsFromAssembly()
    .WithPromptsFromAssembly();

await builder.Build().RunAsync();
