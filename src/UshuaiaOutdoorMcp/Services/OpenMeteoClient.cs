using System.Globalization;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Logging;
using ModelContextProtocol;
using Polly;
using Polly.Timeout;

namespace UshuaiaOutdoor.Services;

/// <summary>
/// Cliente de Open-Meteo (https://open-meteo.com): API de clima gratuita y sin API key.
/// Es un typed HttpClient (AddHttpClient en Program.cs): la BaseAddress, los reintentos y el
/// timeout se configuran afuera, así en los tests se le pasa un HttpClient con un handler falso.
/// </summary>
/// <remarks>
/// Todo error de Open-Meteo (red, timeout, 429/5xx, JSON inválido) se traduce acá a una
/// <see cref="WeatherServiceException"/> con un mensaje en español para el modelo, y el detalle
/// técnico va al log (stderr). Es el único lugar que conoce los detalles HTTP, y así ninguna
/// tool puede "olvidarse" de manejar el error.
/// </remarks>
public class OpenMeteoClient(HttpClient http, ILogger<OpenMeteoClient> logger)
{
    private const string HourlyVars =
        "temperature_2m,apparent_temperature,precipitation_probability,precipitation," +
        "snowfall,wind_speed_10m,wind_gusts_10m,weather_code";

    private const string DailyVars =
        "sunrise,sunset,daylight_duration,temperature_2m_max,temperature_2m_min," +
        "precipitation_sum,precipitation_probability_max,wind_gusts_10m_max";

    /// <param name="elevationM">
    /// Si se indica, Open-Meteo ajusta el pronóstico a esa altura (útil para cumbres).
    /// </param>
    /// <exception cref="WeatherServiceException">Open-Meteo no respondió o respondió algo inválido.</exception>
    public async Task<Forecast> GetForecastAsync(
        double lat, double lon, DateOnly from, DateOnly to, int? elevationM = null,
        CancellationToken ct = default)
    {
        var inv = CultureInfo.InvariantCulture;
        var url =
            $"v1/forecast?latitude={lat.ToString(inv)}&longitude={lon.ToString(inv)}" +
            $"&hourly={HourlyVars}&daily={DailyVars}" +
            $"&timezone={Uri.EscapeDataString(UshuaiaTime.TimeZoneId)}&wind_speed_unit=kmh" +
            $"&start_date={from:yyyy-MM-dd}&end_date={to:yyyy-MM-dd}" +
            (elevationM is int e ? $"&elevation={e}" : "");

        try
        {
            using var response = await http.GetAsync(url, ct);
            if (!response.IsSuccessStatusCode)
                throw await FromStatusCodeAsync(response, url, ct);

            var forecast = await response.Content.ReadFromJsonAsync<Forecast>(ct);
            if (forecast?.Hourly?.Time is null || forecast.Daily?.Time is null)
            {
                logger.LogError("Open-Meteo devolvió un JSON sin los bloques hourly/daily. URL: {Url}", url);
                throw WeatherServiceException.InvalidResponse();
            }
            return forecast;
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            // Canceló el que llamó (por ejemplo, el cliente MCP mandó notifications/cancelled):
            // no es un error del servicio, se deja propagar tal cual.
            throw;
        }
        catch (WeatherServiceException)
        {
            throw;
        }
        catch (Exception ex) when (ex is OperationCanceledException or TimeoutRejectedException)
        {
            // TaskCanceledException sin cancelación del llamador = timeout del HttpClient;
            // TimeoutRejectedException = timeout de Polly (por intento o total).
            logger.LogWarning(ex, "Timeout consultando Open-Meteo. URL: {Url}", url);
            throw WeatherServiceException.Unavailable(ex);
        }
        catch (ExecutionRejectedException ex)
        {
            // Circuit breaker abierto u otro rechazo de la estrategia de resiliencia.
            logger.LogWarning(ex, "La estrategia de resiliencia rechazó la llamada a Open-Meteo. URL: {Url}", url);
            throw WeatherServiceException.Unavailable(ex);
        }
        catch (HttpRequestException ex)
        {
            logger.LogWarning(ex, "Error de red consultando Open-Meteo. URL: {Url}", url);
            throw WeatherServiceException.Unavailable(ex);
        }
        catch (Exception ex) when (ex is JsonException or NotSupportedException)
        {
            // JsonException: JSON roto o con tipos inesperados. NotSupportedException: no vino JSON (p. ej. HTML de un proxy).
            logger.LogError(ex, "Open-Meteo devolvió un JSON inválido. URL: {Url}", url);
            throw WeatherServiceException.InvalidResponse(ex);
        }
    }

    private async Task<WeatherServiceException> FromStatusCodeAsync(
        HttpResponseMessage response, string url, CancellationToken ct)
    {
        var status = (int)response.StatusCode;
        var body = await response.Content.ReadAsStringAsync(ct);
        if (body.Length > 500) body = body[..500];
        logger.LogWarning("Open-Meteo respondió HTTP {Status}. URL: {Url}. Cuerpo: {Body}", status, url, body);

        return status switch
        {
            429 => WeatherServiceException.RateLimited(),
            >= 500 => WeatherServiceException.Unavailable(),
            // 400: Open-Meteo rechaza parámetros (coordenadas, fechas fuera de rango, etc.).
            _ => WeatherServiceException.Rejected(status),
        };
    }
}

/// <summary>
/// Falla del servicio de clima, con un mensaje pensado para el modelo (en español y accionable).
/// Hereda de <see cref="McpException"/> porque el SDK de MCP manda el Message de esas excepciones
/// al cliente como resultado con isError = true (y <c>ToolErrorFilter</c> lo deja limpio, sin prefijo);
/// cualquier otra excepción llega como un genérico "An error occurred invoking ...".
/// El detalle técnico NO va en el mensaje: va al log.
/// </summary>
public class WeatherServiceException(WeatherErrorKind kind, string message, Exception? inner = null)
    : McpException(message, inner)
{
    public WeatherErrorKind Kind { get; } = kind;

    public static WeatherServiceException Unavailable(Exception? inner = null) => new(
        WeatherErrorKind.Unavailable,
        "El servicio de clima (Open-Meteo) no respondió. Probá de nuevo en unos minutos. " +
        "Mientras tanto, listar_rutas y detalle_ruta siguen funcionando porque no dependen del clima.",
        inner);

    public static WeatherServiceException RateLimited() => new(
        WeatherErrorKind.RateLimited,
        "El servicio de clima (Open-Meteo) está limitando las consultas por exceso de pedidos. " +
        "Esperá un par de minutos antes de volver a consultar y evitá pedir muchos pronósticos seguidos.");

    public static WeatherServiceException InvalidResponse(Exception? inner = null) => new(
        WeatherErrorKind.InvalidResponse,
        "El servicio de clima (Open-Meteo) devolvió una respuesta que no se pudo interpretar. " +
        "Probá de nuevo en unos minutos; si sigue pasando, avisale al usuario que el pronóstico no está disponible.",
        inner);

    public static WeatherServiceException Rejected(int status) => new(
        WeatherErrorKind.Rejected,
        $"El servicio de clima (Open-Meteo) rechazó la consulta (HTTP {status}). " +
        "Revisá coordenadas, altura y fecha; reintentar con los mismos datos no va a funcionar.");
}

public enum WeatherErrorKind { Unavailable, RateLimited, InvalidResponse, Rejected }

// ---- Modelos de la respuesta de Open-Meteo (arrays paralelos por variable) ----

public record Forecast(
    [property: JsonPropertyName("elevation")] double Elevation,
    [property: JsonPropertyName("hourly")] HourlyData Hourly,
    [property: JsonPropertyName("daily")] DailyData Daily);

public record HourlyData(
    [property: JsonPropertyName("time")] string[] Time,
    [property: JsonPropertyName("temperature_2m")] double?[] Temperature,
    [property: JsonPropertyName("apparent_temperature")] double?[] ApparentTemperature,
    [property: JsonPropertyName("precipitation_probability")] int?[] PrecipitationProbability,
    [property: JsonPropertyName("precipitation")] double?[] Precipitation,
    [property: JsonPropertyName("snowfall")] double?[] Snowfall,
    [property: JsonPropertyName("wind_speed_10m")] double?[] WindSpeed,
    [property: JsonPropertyName("wind_gusts_10m")] double?[] WindGusts,
    [property: JsonPropertyName("weather_code")] int?[] WeatherCode);

public record DailyData(
    [property: JsonPropertyName("time")] string[] Time,
    [property: JsonPropertyName("sunrise")] string[] Sunrise,
    [property: JsonPropertyName("sunset")] string[] Sunset,
    [property: JsonPropertyName("daylight_duration")] double?[] DaylightDurationSeconds,
    [property: JsonPropertyName("temperature_2m_max")] double?[] TempMax,
    [property: JsonPropertyName("temperature_2m_min")] double?[] TempMin,
    [property: JsonPropertyName("precipitation_sum")] double?[] PrecipitationSum,
    [property: JsonPropertyName("precipitation_probability_max")] int?[] PrecipitationProbabilityMax,
    [property: JsonPropertyName("wind_gusts_10m_max")] double?[] WindGustsMax);

public static class WeatherCodes
{
    /// <summary>Traduce los códigos WMO que usa Open-Meteo.</summary>
    public static string Describe(int? code) => code switch
    {
        0 => "despejado",
        1 or 2 => "parcialmente nublado",
        3 => "nublado",
        45 or 48 => "niebla",
        51 or 53 or 55 or 56 or 57 => "llovizna",
        61 or 63 or 65 or 66 or 67 => "lluvia",
        71 or 73 or 75 or 77 => "nieve",
        80 or 81 or 82 => "chaparrones",
        85 or 86 => "chaparrones de nieve",
        95 or 96 or 99 => "tormenta",
        _ => "sin dato"
    };
}
