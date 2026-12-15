using System.Globalization;
using System.Net.Http.Json;
using System.Text.Json.Serialization;

namespace UshuaiaOutdoor.Services;

/// <summary>
/// Cliente de Open-Meteo (https://open-meteo.com): API de clima gratuita y sin API key.
/// </summary>
public class OpenMeteoClient(HttpClient http)
{
    private const string TimeZone = "America/Argentina/Ushuaia";

    private const string HourlyVars =
        "temperature_2m,apparent_temperature,precipitation_probability,precipitation," +
        "snowfall,wind_speed_10m,wind_gusts_10m,weather_code";

    private const string DailyVars =
        "sunrise,sunset,daylight_duration,temperature_2m_max,temperature_2m_min," +
        "precipitation_sum,precipitation_probability_max,wind_gusts_10m_max";

    /// <param name="elevationM">
    /// Si se indica, Open-Meteo ajusta el pronóstico a esa altura (útil para cumbres).
    /// </param>
    public async Task<Forecast> GetForecastAsync(
        double lat, double lon, DateOnly from, DateOnly to, int? elevationM = null,
        CancellationToken ct = default)
    {
        var inv = CultureInfo.InvariantCulture;
        var url =
            $"v1/forecast?latitude={lat.ToString(inv)}&longitude={lon.ToString(inv)}" +
            $"&hourly={HourlyVars}&daily={DailyVars}" +
            $"&timezone={Uri.EscapeDataString(TimeZone)}&wind_speed_unit=kmh" +
            $"&start_date={from:yyyy-MM-dd}&end_date={to:yyyy-MM-dd}" +
            (elevationM is int e ? $"&elevation={e}" : "");

        var forecast = await http.GetFromJsonAsync<Forecast>(url, ct);
        return forecast ?? throw new InvalidOperationException("Open-Meteo devolvió una respuesta vacía.");
    }
}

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
