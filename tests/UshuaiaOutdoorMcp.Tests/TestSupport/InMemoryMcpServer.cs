using System.IO.Pipelines;
using Microsoft.Extensions.DependencyInjection;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;
using UshuaiaOutdoor;

namespace UshuaiaOutdoorMcp.Tests.TestSupport;

/// <summary>
/// El servidor MCP real (las mismas primitivas que Program.cs, vía <see cref="McpServerSetup"/>) conectado a un
/// <see cref="McpClient"/> real por dos pipes en memoria, en vez de stdin/stdout. Sirve para probar lo que ve un
/// cliente (resources/list, resources/read, tools/list...) con el JSON-RPC de verdad, sin procesos ni red.
/// Los servicios son los de <see cref="ToolTestContext"/>: catálogo de prueba, Open-Meteo falso y reloj fijo.
/// </summary>
public sealed class InMemoryMcpServer : IAsyncDisposable
{
    private readonly ServiceProvider _services;
    private readonly CancellationTokenSource _stop;
    private readonly Task _serverRun;

    private InMemoryMcpServer(ServiceProvider services, CancellationTokenSource stop, Task serverRun, McpClient client)
    {
        _services = services;
        _stop = stop;
        _serverRun = serverRun;
        Client = client;
    }

    public McpClient Client { get; }

    public static async Task<InMemoryMcpServer> StartAsync(ToolTestContext? context = null)
    {
        var ctx = context ?? new ToolTestContext();
        var clientToServer = new Pipe();
        var serverToClient = new Pipe();

        var services = new ServiceCollection();
        services.AddLogging();
        // Hay que registrarlos ANTES de crear las tools: el SDK decide qué parámetros son servicios (inyectados)
        // y cuáles son argumentos del modelo (van al JSON schema) según lo que haya en el contenedor.
        services.AddSingleton(ctx.Trails);
        services.AddSingleton(ctx.Meteo);
        services.AddSingleton(ctx.Evaluator);
        services.AddSingleton<TimeProvider>(ctx.Clock);
        services.AddMcpServer()
            .WithStreamServerTransport(clientToServer.Reader.AsStream(), serverToClient.Writer.AsStream())
            .WithUshuaiaOutdoorPrimitives();

        var provider = services.BuildServiceProvider();
        var stop = new CancellationTokenSource();
        var server = provider.GetRequiredService<McpServer>();
        var serverRun = server.RunAsync(stop.Token);

        var client = await McpClient.CreateAsync(
            new StreamClientTransport(clientToServer.Writer.AsStream(), serverToClient.Reader.AsStream()));
        return new InMemoryMcpServer(provider, stop, serverRun, client);
    }

    /// <summary>Texto del primer contenido de <c>resources/read</c> (las fichas son un solo bloque Markdown).</summary>
    public async Task<TextResourceContents> ReadTextAsync(string uri)
    {
        var result = await Client.ReadResourceAsync(uri);
        return result.Contents.ShouldHaveSingleItem().ShouldBeOfType<TextResourceContents>();
    }

    public async ValueTask DisposeAsync()
    {
        await Client.DisposeAsync();
        await _stop.CancelAsync();
        try { await _serverRun; } catch (OperationCanceledException) { }
        await _services.DisposeAsync();
        _stop.Dispose();
    }
}
