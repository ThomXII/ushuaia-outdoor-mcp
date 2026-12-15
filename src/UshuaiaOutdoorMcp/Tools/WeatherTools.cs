using System.ComponentModel;
using System.Text;
using ModelContextProtocol.Server;
using UshuaiaOutdoor.Models;
using UshuaiaOutdoor.Services;

namespace UshuaiaOutdoor.Tools;

[McpServerToolType]
public static class WeatherTools
{
    private static DateOnly Today =>
        DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(DateTime.UtcNow, ArgentinaTz));

    private static readonly TimeZoneInfo ArgentinaTz =
        TimeZoneInfo.FindSystemTimeZoneById(OperatingSystem.IsWindows()
            ? "Argentina Standard Time"
            : "America/Argentina/Ushuaia");

    [McpServerTool(Name = "pronostico_ruta", ReadOnly = true)]
    [Description("Pronóstico día por día para una ruta, calculado a su altura máxima: " +
                 "temperaturas, viento, precipitación y horas de luz.")]
    public static async Task<string> TrailForecast(
        TrailRepository repo,
        OpenMeteoClient meteo,
        [Description("Id de la ruta o parte de su nombre.")] string ruta,
        [Description("Cantidad de días a pronosticar, de 1 a 14. Por defecto 3.")] int dias = 3,
        CancellationToken ct = default)
    {
        var t = repo.Find(ruta);
        if (t is null) return $"No encontré la ruta '{ruta}'.";

        dias = Math.Clamp(dias, 1, 14);
        var f = await meteo.GetForecastAsync(t.Lat, t.Lon, Today, Today.AddDays(dias - 1), t.MaxElevationM, ct);
        var d = f.Daily;

        var sb = new StringBuilder($"Pronóstico para {t.Name} (a {t.MaxElevationM} m):\n");
        for (var i = 0; i < d.Time.Length; i++)
        {
            var luz = TimeSpan.FromSeconds(d.DaylightDurationSeconds[i] ?? 0);
            sb.AppendLine(
                $"- {d.Time[i]}: {d.TempMin[i]:0}° / {d.TempMax[i]:0}° · " +
                $"ráfagas máx. {d.WindGustsMax[i]:0} km/h · " +
                $"precip. {d.PrecipitationSum[i]:0.0} mm ({d.PrecipitationProbabilityMax[i]}%) · " +
                $"sol {d.Sunrise[i][11..]}–{d.Sunset[i][11..]} ({luz.Hours} h {luz.Minutes} min de luz)");
        }
        return sb.ToString();
    }

    [McpServerTool(Name = "evaluar_salida", ReadOnly = true)]
    [Description("Evalúa si conviene hacer una ruta en una fecha. Devuelve un semáforo " +
                 "(VERDE / AMARILLO / ROJO), el mejor horario de salida según viento, frío, " +
                 "lluvia y horas de luz, y las advertencias.")]
    public static async Task<string> EvaluateOuting(
        TrailRepository repo,
        OpenMeteoClient meteo,
        ConditionsEvaluator evaluator,
        [Description("Id de la ruta o parte de su nombre.")] string ruta,
        [Description("Fecha en formato yyyy-MM-dd (hasta 14 días adelante). Vacío = hoy.")] string? fecha = null,
        CancellationToken ct = default)
    {
        var t = repo.Find(ruta);
        if (t is null) return $"No encontré la ruta '{ruta}'.";

        var date = Today;
        if (!string.IsNullOrWhiteSpace(fecha) && !DateOnly.TryParseExact(fecha.Trim(), "yyyy-MM-dd", out date))
            return $"La fecha '{fecha}' no es válida. Usá el formato yyyy-MM-dd.";
        if (date < Today || date > Today.AddDays(14))
            return "Solo puedo evaluar fechas desde hoy hasta 14 días adelante.";

        var f = await meteo.GetForecastAsync(t.Lat, t.Lon, date, date, t.MaxElevationM, ct);
        var ev = evaluator.Evaluate(f, t, date);

        var sb = new StringBuilder();
        sb.AppendLine($"{t.Name} · {date:yyyy-MM-dd} → {ev.Overall.ToString().ToUpperInvariant()}");
        sb.AppendLine($"Luz: {ev.Sunrise:HH:mm} a {ev.Sunset:HH:mm} · duración estimada {t.DurationH} h");
        if (ev.WindowStart is DateTime s && ev.WindowEnd is DateTime e)
            sb.AppendLine($"Mejor ventana: {s:HH:mm} a {e:HH:mm}");
        foreach (var w in ev.Warnings)
            sb.AppendLine($"- {w}");
        sb.AppendLine("Recordá: es una guía orientativa. Avisá a alguien tu itinerario y consultá fuentes oficiales.");
        return sb.ToString();
    }

    [McpServerTool(Name = "pronostico_por_hora", ReadOnly = true)]
    [Description("Pronóstico hora por hora para cualquier coordenada (por ejemplo, un lugar que no está en el catálogo).")]
    public static async Task<string> HourlyForecast(
        OpenMeteoClient meteo,
        [Description("Latitud (Ushuaia ≈ -54.8)")] double lat,
        [Description("Longitud (Ushuaia ≈ -68.3)")] double lon,
        [Description("Altura en metros para ajustar el pronóstico. Opcional.")] int? altura = null,
        [Description("Fecha yyyy-MM-dd. Vacío = hoy.")] string? fecha = null,
        CancellationToken ct = default)
    {
        var date = Today;
        if (!string.IsNullOrWhiteSpace(fecha) && !DateOnly.TryParseExact(fecha.Trim(), "yyyy-MM-dd", out date))
            return $"La fecha '{fecha}' no es válida.";

        var f = await meteo.GetForecastAsync(lat, lon, date, date, altura, ct);
        var h = f.Hourly;
        var sb = new StringBuilder($"Pronóstico por hora ({date:yyyy-MM-dd}, {f.Elevation:0} m):\n");
        for (var i = 0; i < h.Time.Length; i += 2) // cada 2 horas, para no saturar al modelo
            sb.AppendLine(
                $"- {h.Time[i][11..]}: {h.Temperature[i]:0}° (ST {h.ApparentTemperature[i]:0}°) · " +
                $"{WeatherCodes.Describe(h.WeatherCode[i])} · viento {h.WindSpeed[i]:0} km/h, ráfagas {h.WindGusts[i]:0} · " +
                $"precip. {h.PrecipitationProbability[i]}%");
        return sb.ToString();
    }
}
