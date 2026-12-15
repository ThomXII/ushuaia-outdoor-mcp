using ModelContextProtocol;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;

namespace UshuaiaOutdoor.Tools;

/// <summary>
/// Filtro de tools/call: convierte las <see cref="McpException"/> que tiran las tools
/// (validación de inputs, <see cref="Services.WeatherServiceException"/>) en un resultado con
/// isError = true y el mensaje tal cual, en español.
/// </summary>
/// <remarks>
/// Sin este filtro el SDK igual manda el Message de una McpException, pero con el prefijo
/// "An error occurred invoking '...': ". Cualquier otra excepción (un bug) sigue llegando como el
/// genérico del SDK, que es lo correcto: no hay que filtrarle al modelo detalles internos.
/// isError = true le indica al modelo que la llamada falló (no que el pronóstico dice eso),
/// así puede corregir los argumentos o avisarle al usuario en vez de inventar datos.
/// </remarks>
public static class ToolErrorFilter
{
    public static McpRequestHandler<CallToolRequestParams, CallToolResult> Apply(
        McpRequestHandler<CallToolRequestParams, CallToolResult> next) =>
        async (context, ct) =>
        {
            try
            {
                return await next(context, ct);
            }
            catch (McpException ex) when (ex is not McpProtocolException)
            {
                return new CallToolResult
                {
                    IsError = true,
                    Content = [new TextContentBlock { Text = ex.Message }]
                };
            }
        };
}
