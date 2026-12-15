using System.Globalization;
using UshuaiaOutdoor.Models;

namespace UshuaiaOutdoor.Services;

public enum Level { Verde = 0, Amarillo = 1, Rojo = 2 }

public record HourCheck(DateTime Time, Level Level, List<string> Reasons);

public record Evaluation(
    Level Overall,
    DateTime? WindowStart,
    DateTime? WindowEnd,
    DateTime Sunrise,
    DateTime Sunset,
    List<string> Warnings);

/// <summary>
/// La "lógica de negocio" del proyecto: decide si conviene salir y en qué horario.
/// Los umbrales son orientativos: ajustalos con tu experiencia local.
/// </summary>
public class ConditionsEvaluator
{
    // Ráfagas (km/h). En tramos expuestos somos más estrictos.
    private const double GustYellow = 45, GustRed = 70, ExposedPenalty = 10;
    // Sensación térmica (°C)
    private const double ColdYellow = -4, ColdRed = -12;
    // Lluvia y nieve
    private const int RainProbYellow = 60;
    private const double RainMmRed = 3, SnowCmYellow = 0.2;

    public HourCheck CheckHour(HourlyData h, int i, Trail trail)
    {
        var reasons = new List<string>();
        var level = Level.Verde;
        void Raise(Level l, string why) { if (l > level) level = l; reasons.Add(why); }

        var penalty = trail.Exposed ? ExposedPenalty : 0;
        var gust = h.WindGusts[i] ?? 0;
        if (gust >= GustRed - penalty) Raise(Level.Rojo, $"ráfagas de {gust:0} km/h");
        else if (gust >= GustYellow - penalty) Raise(Level.Amarillo, $"ráfagas de {gust:0} km/h");

        var feels = h.ApparentTemperature[i] ?? 0;
        if (feels <= ColdRed) Raise(Level.Rojo, $"sensación térmica {feels:0} °C");
        else if (feels <= ColdYellow) Raise(Level.Amarillo, $"sensación térmica {feels:0} °C");

        var rainMm = h.Precipitation[i] ?? 0;
        var rainProb = h.PrecipitationProbability[i] ?? 0;
        if (rainMm >= RainMmRed) Raise(Level.Rojo, $"precipitación fuerte ({rainMm:0.0} mm/h)");
        else if (rainProb >= RainProbYellow) Raise(Level.Amarillo, $"{rainProb}% prob. de precipitación");

        var snow = h.Snowfall[i] ?? 0;
        if (snow >= SnowCmYellow) Raise(Level.Amarillo, $"nevada ({snow:0.0} cm/h)");

        return new HourCheck(ParseTime(h.Time[i]), level, reasons);
    }

    /// <summary>
    /// Busca, dentro de las horas de luz del día, la ventana de N horas (N = duración de la ruta)
    /// con mejores condiciones: primero la que no tenga horas rojas y menos horas amarillas.
    /// </summary>
    public Evaluation Evaluate(Forecast f, Trail trail, DateOnly date)
    {
        var dayIdx = Array.IndexOf(f.Daily.Time, date.ToString("yyyy-MM-dd"));
        if (dayIdx < 0) throw new ArgumentException($"No hay pronóstico para {date:yyyy-MM-dd}.");

        var sunrise = ParseTime(f.Daily.Sunrise[dayIdx]);
        var sunset = ParseTime(f.Daily.Sunset[dayIdx]);

        var hours = Enumerable.Range(0, f.Hourly.Time.Length)
            .Select(i => CheckHour(f.Hourly, i, trail))
            .Where(c => DateOnly.FromDateTime(c.Time) == date && c.Time >= sunrise.AddMinutes(-45) && c.Time.AddHours(1) <= sunset)
            .ToList();

        var warnings = new List<string>();
        var needed = (int)Math.Ceiling(trail.DurationH);

        if (hours.Count < needed)
        {
            warnings.Add($"Hay menos horas de luz ({hours.Count} h) que la duración estimada de la ruta ({trail.DurationH} h).");
            return new Evaluation(Level.Rojo, null, null, sunrise, sunset, warnings);
        }

        // Ventana deslizante: (cantidad de rojas, cantidad de amarillas, hora de inicio) -> la menor gana
        var best = Enumerable.Range(0, hours.Count - needed + 1)
            .Select(start => hours.Skip(start).Take(needed).ToList())
            .OrderBy(w => w.Count(h => h.Level == Level.Rojo))
            .ThenBy(w => w.Count(h => h.Level == Level.Amarillo))
            .ThenBy(w => w[0].Time)
            .First();

        var overall = best.Max(h => h.Level);
        if (overall == Level.Rojo)
            warnings.Add("No hay una ventana segura para esta ruta en este día. Mejor elegir otra fecha o una ruta menos expuesta.");
        foreach (var reason in best.SelectMany(h => h.Reasons).Distinct())
            warnings.Add(reason);

        var end = best[^1].Time.AddHours(1);
        if (end > sunset.AddHours(-1))
            warnings.Add($"Terminarías cerca del atardecer ({sunset:HH:mm}). Llevá frontal.");
        if (trail.Approximate)
            warnings.Add("Los datos de esta ruta son aproximados: verificá distancia y desnivel.");

        return new Evaluation(overall, best[0].Time, end, sunrise, sunset, warnings);
    }

    public static DateTime ParseTime(string iso) =>
        DateTime.ParseExact(iso, "yyyy-MM-dd'T'HH:mm", CultureInfo.InvariantCulture);
}
