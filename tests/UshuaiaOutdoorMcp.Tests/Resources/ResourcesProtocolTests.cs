using ModelContextProtocol;
using ModelContextProtocol.Client;
using UshuaiaOutdoorMcp.Tests.TestSupport;

namespace UshuaiaOutdoorMcp.Tests.Resources;

/// <summary>
/// Lo que ve un cliente MCP real: el servidor con las mismas primitivas que Program.cs, hablando JSON-RPC por
/// pipes en memoria (<see cref="InMemoryMcpServer"/>). Prueba el registro en el SDK, no solo los métodos.
/// </summary>
public class ResourcesProtocolTests : IAsyncLifetime
{
    private InMemoryMcpServer _server = null!;
    private McpClient Client => _server.Client;

    public async Task InitializeAsync() => _server = await InMemoryMcpServer.StartAsync();
    public async Task DisposeAsync() => await _server.DisposeAsync();

    [Fact]
    public void The_server_announces_tools_prompts_and_resources_capabilities()
    {
        var capabilities = Client.ServerCapabilities;

        capabilities.Tools.ShouldNotBeNull();
        capabilities.Prompts.ShouldNotBeNull();
        capabilities.Resources.ShouldNotBeNull();
    }

    [Fact]
    public async Task Lists_the_five_tools_and_the_prompt()
    {
        var tools = await Client.ListToolsAsync();
        var prompts = await Client.ListPromptsAsync();

        tools.Select(t => t.Name).Order().ShouldBe(
            ["detalle_ruta", "evaluar_salida", "listar_rutas", "pronostico_por_hora", "pronostico_ruta"]);
        prompts.Select(p => p.Name).ShouldBe(["planificar_salida"]);
    }

    [Fact]
    public async Task Injected_services_are_not_exposed_as_tool_arguments()
    {
        // Si TrailRepository no estuviera registrado, el SDK lo tomaría como argumento del modelo.
        var detail = (await Client.ListToolsAsync()).Single(t => t.Name == "detalle_ruta");

        detail.JsonSchema.GetProperty("properties").EnumerateObject().Select(p => p.Name).ShouldBe(["ruta"]);
    }

    [Fact]
    public async Task Resources_list_has_one_sheet_per_trail_plus_the_catalog()
    {
        var resources = await Client.ListResourcesAsync();

        resources.Select(r => r.Uri).Order().ShouldBe(
        [
            "trail://catalog",
            "trail://cerro-guanaco",
            "trail://costanera",
            "trail://laguna-esmeralda",
            "trail://mirador-costanera",
        ]);
        resources.ShouldAllBe(r => r.MimeType == "text/markdown");
        resources.Single(r => r.Uri == "trail://catalog").Title.ShouldBe("Catálogo de rutas de Ushuaia");
        resources.Single(r => r.Uri == "trail://cerro-guanaco").Title.ShouldBe("Cerro Guanaco");
    }

    [Fact]
    public async Task The_trail_sheet_is_published_as_a_resource_template()
    {
        var template = (await Client.ListResourceTemplatesAsync()).ShouldHaveSingleItem();

        template.UriTemplate.ShouldBe("trail://{id}");
        template.Name.ShouldBe("ficha_ruta");
        template.MimeType.ShouldBe("text/markdown");
        template.Description.ShouldNotBeNullOrWhiteSpace();
    }

    [Fact]
    public async Task Reading_a_trail_uri_returns_its_markdown_sheet()
    {
        var content = await _server.ReadTextAsync("trail://cerro-guanaco");

        content.Uri.ShouldBe("trail://cerro-guanaco");
        content.MimeType.ShouldBe("text/markdown");
        content.Text.ShouldStartWith("# Cerro Guanaco");
        content.Text.ShouldContain("| Altura máxima | 970 m |");
    }

    [Fact]
    public async Task Reading_the_catalog_uri_returns_the_catalog_and_not_a_trail_named_catalog()
    {
        // trail://catalog también "encaja" en el template trail://{id}: el SDK prueba primero los resources exactos.
        var content = await _server.ReadTextAsync("trail://catalog");

        content.Text.ShouldStartWith("# Catálogo de rutas de Ushuaia");
    }

    [Fact]
    public async Task Every_listed_resource_can_be_read()
    {
        foreach (var resource in await Client.ListResourcesAsync())
            (await _server.ReadTextAsync(resource.Uri)).Text.ShouldNotBeNullOrWhiteSpace();
    }

    [Fact]
    public async Task Reading_an_unknown_trail_is_a_resource_not_found_error()
    {
        var ex = await Should.ThrowAsync<McpProtocolException>(() => Client.ReadResourceAsync("trail://aconcagua").AsTask());

        ex.ErrorCode.ShouldBe(McpErrorCode.ResourceNotFound);
        ex.Message.ShouldContain("No existe la ruta 'aconcagua'");
    }
}
