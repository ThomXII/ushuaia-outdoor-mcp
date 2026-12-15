using ModelContextProtocol;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;
using UshuaiaOutdoor.Services;
using UshuaiaOutdoor.Tools;

namespace UshuaiaOutdoorMcp.Tests.Tools;

/// <summary>
/// Filtro de tools/call: los errores esperables (McpException) vuelven al modelo como resultado con isError = true
/// y el mensaje limpio; cualquier otra excepción sigue de largo (el SDK la convierte en un error genérico).
/// </summary>
public class ToolErrorFilterTests
{
    private static McpRequestHandler<CallToolRequestParams, CallToolResult> Filter(
        Func<CallToolResult> tool) => ToolErrorFilter.Apply((_, _) => ValueTask.FromResult(tool()));

    // El filtro no mira el request, así que alcanza con null.
    private static ValueTask<CallToolResult> Call(McpRequestHandler<CallToolRequestParams, CallToolResult> handler) =>
        handler(null!, CancellationToken.None);

    [Fact]
    public async Task A_successful_result_passes_through_untouched()
    {
        var ok = new CallToolResult { Content = [new TextContentBlock { Text = "VERDE" }] };

        var result = await Call(Filter(() => ok));

        result.ShouldBeSameAs(ok);
    }

    [Fact]
    public async Task An_expected_error_becomes_an_is_error_result_with_the_plain_message()
    {
        var result = await Call(Filter(() => throw new McpException("No encontré la ruta 'x'.")));

        result.IsError.ShouldBe(true);
        result.Content.ShouldHaveSingleItem().ShouldBeOfType<TextContentBlock>().Text.ShouldBe("No encontré la ruta 'x'.");
    }

    [Fact]
    public async Task A_weather_service_error_also_becomes_an_is_error_result()
    {
        var result = await Call(Filter(() => throw WeatherServiceException.RateLimited()));

        result.IsError.ShouldBe(true);
        result.Content.ShouldHaveSingleItem().ShouldBeOfType<TextContentBlock>().Text
            .ShouldStartWith("El servicio de clima (Open-Meteo) está limitando las consultas");
    }

    [Fact]
    public async Task A_bug_is_not_swallowed_so_internal_details_never_reach_the_model()
    {
        var handler = Filter(() => throw new NullReferenceException("detalle interno"));

        await Should.ThrowAsync<NullReferenceException>(async () => await Call(handler));
    }

    [Fact]
    public async Task Protocol_errors_are_left_to_the_sdk()
    {
        var handler = Filter(() => throw new McpProtocolException("Unknown tool", McpErrorCode.InvalidParams));

        await Should.ThrowAsync<McpProtocolException>(async () => await Call(handler));
    }
}
