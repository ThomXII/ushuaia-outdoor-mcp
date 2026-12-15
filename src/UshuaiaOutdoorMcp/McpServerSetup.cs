using Microsoft.Extensions.DependencyInjection;
using UshuaiaOutdoor.Resources;
using UshuaiaOutdoor.Tools;

namespace UshuaiaOutdoor;

/// <summary>
/// Las tres primitivas de MCP del servidor, en un solo lugar: Program.cs las usa con transporte stdio y los
/// tests con un transporte en memoria, así los tests prueban exactamente lo que ve un cliente real.
/// </summary>
public static class McpServerSetup
{
    public static IMcpServerBuilder WithUshuaiaOutdoorPrimitives(this IMcpServerBuilder builder)
    {
        var assembly = typeof(McpServerSetup).Assembly;
        return builder
            // Tools ([McpServerToolType]): acciones que decide el MODELO (clima, semáforo, catálogo).
            .WithToolsFromAssembly(assembly)
            // Prompts ([McpServerPromptType]): plantillas que elige el USUARIO desde el cliente.
            .WithPromptsFromAssembly(assembly)
            // Resources ([McpServerResourceType]): datos con URI que la APP adjunta al contexto (fichas de ruta).
            .WithResourcesFromAssembly(assembly)
            // El template trail://{id} no enumera ids: este handler lista una entrada por ruta en resources/list.
            .WithListResourcesHandler(TrailResources.ListTrails)
            // tools/call: McpException (input inválido, clima caído) → resultado con isError = true.
            .WithRequestFilters(filters => filters.AddCallToolFilter(ToolErrorFilter.Apply));
    }
}
