using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using UshuaiaOutdoor.Services;
using UshuaiaOutdoor.Tools;

var builder = Host.CreateApplicationBuilder(args);

// IMPORTANTE: en un servidor MCP por stdio, la salida estándar (stdout) es el canal
// del protocolo. Todo log tiene que ir a stderr, si no, rompe la comunicación.
builder.Logging.AddConsole(o => o.LogToStandardErrorThreshold = LogLevel.Trace);

// Servicios propios (se inyectan como parámetros en los métodos de las tools)

// Typed HttpClient: IHttpClientFactory administra los handlers (sin agotar sockets ni quedar con DNS viejo)
// y le suma el pipeline de resiliencia estándar de Microsoft.Extensions.Http.Resilience:
// reintentos con backoff exponencial + jitter (ante 408/429/5xx, errores de red y timeouts por intento),
// circuit breaker y timeouts. El timeout TOTAL (incluyendo reintentos) es de 20 s para que el modelo
// no quede esperando: después de eso la tool devuelve "el servicio de clima no respondió".
// La URL base se puede pisar con la variable de entorno OpenMeteo__BaseUrl (útil para simular una caída).
var openMeteoBaseUrl = builder.Configuration["OpenMeteo:BaseUrl"] ?? "https://api.open-meteo.com/";
builder.Services
    .AddHttpClient<OpenMeteoClient>(http => http.BaseAddress = new Uri(openMeteoBaseUrl))
    .AddStandardResilienceHandler(o =>
    {
        o.TotalRequestTimeout.Timeout = TimeSpan.FromSeconds(20);
        o.AttemptTimeout.Timeout = TimeSpan.FromSeconds(8);
        o.Retry.MaxRetryAttempts = 2;
        o.Retry.Delay = TimeSpan.FromSeconds(1);
    });
// Los logs de cada request HTTP (nivel Information) ensucian stderr; solo warnings para arriba.
builder.Logging.AddFilter("System.Net.Http.HttpClient", LogLevel.Warning);

// Reloj inyectable: las tools nunca leen DateTime.Now (en los tests se reemplaza por FakeTimeProvider).
builder.Services.AddSingleton(TimeProvider.System);
// Catálogo de rutas. Por defecto Data/trails.json junto al exe; Trails:Path (variable de entorno Trails__Path)
// apunta a otro archivo, útil para probar el fail fast con un catálogo roto sin tocar el real.
var trailsPath = builder.Configuration["Trails:Path"];
builder.Services.AddSingleton(_ => string.IsNullOrWhiteSpace(trailsPath) ? new TrailRepository() : new TrailRepository(trailsPath));
builder.Services.AddSingleton<ConditionsEvaluator>();

// Servidor MCP: transporte stdio + todas las clases marcadas con [McpServerToolType] / [McpServerPromptType].
// El filtro de tools/call convierte los errores "esperables" (McpException) en un resultado con isError = true.
builder.Services
    .AddMcpServer()
    .WithStdioServerTransport()
    .WithToolsFromAssembly()
    .WithPromptsFromAssembly()
    .WithRequestFilters(filters => filters.AddCallToolFilter(ToolErrorFilter.Apply));

using var app = builder.Build();

// Fail fast: DI crea los singletons recién cuando alguien los pide (o sea, en la primera tools/call).
// Lo pedimos acá para validar trails.json ANTES de atender el protocolo: si está roto, el servidor no arranca
// y el log (stderr) dice qué ruta y qué campo fallan, en vez de que cada tool falle después con un error genérico.
try
{
    var trails = app.Services.GetRequiredService<TrailRepository>().GetAll();
    app.Services.GetRequiredService<ILoggerFactory>().CreateLogger("UshuaiaOutdoor.Startup")
        .LogInformation("Catálogo de rutas cargado: {Count} rutas.", trails.Count);
}
catch (TrailCatalogException ex)
{
    app.Services.GetRequiredService<ILoggerFactory>().CreateLogger("UshuaiaOutdoor.Startup")
        .LogCritical("{Error}", ex.Message);
    return 1; // al salir, `using var app` libera el host y eso vacía la cola del logger de consola
}

await app.RunAsync();
return 0;
