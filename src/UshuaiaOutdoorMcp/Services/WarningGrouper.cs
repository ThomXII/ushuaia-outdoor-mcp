using System.Globalization;

namespace UshuaiaOutdoor.Services;

/// <summary>
/// Convierte las condiciones hora por hora en una advertencia por tipo, con el rango de valores
/// y las franjas horarias en que se dan. Por ejemplo, en vez de
/// "91% prob. de precipitación", "92% prob. de precipitación", ... devuelve
/// "probabilidad de precipitación 91–95% (10:00–13:00)".
/// </summary>
/// <remarks>
/// Función pura (sin reloj, red ni estado): recibe las horas ya evaluadas y devuelve textos.
/// Las franjas son intervalos [inicio de la primera hora, fin de la última hora]; si la condición
/// se corta y vuelve, salen varias franjas separadas por coma.
/// </remarks>
public static class WarningGrouper
{
    public static IReadOnlyList<string> Summarize(IEnumerable<HourCheck> hours)
    {
        var occurrences = hours
            .OrderBy(h => h.Time)
            .SelectMany(h => h.Conditions.Select(c => (h.Time, Condition: c)))
            .ToList();

        return occurrences
            .GroupBy(o => o.Condition.Kind)
            .OrderBy(g => g.Key)
            .Select(g =>
            {
                var values = g.Select(o => o.Condition.Value).ToList();
                var slots = FormatSlots(g.Select(o => o.Time).Distinct().Order().ToList());
                return $"{Describe(g.Key, values.Min(), values.Max())} ({slots})";
            })
            .ToList();
    }

    private static string Describe(ConditionKind kind, double min, double max) => kind switch
    {
        ConditionKind.Gusts => $"ráfagas de {Range(min, max, "0")} km/h",
        // Para el frío lo relevante es el mínimo: "de -9 a -5 °C" se lee mejor que "-9–-5 °C".
        ConditionKind.ApparentTemperature => min == max
            ? $"sensación térmica {Fmt(min, "0")} °C"
            : $"sensación térmica de {Fmt(min, "0")} a {Fmt(max, "0")} °C",
        ConditionKind.HeavyPrecipitation => $"precipitación fuerte {Range(min, max, "0.0")} mm/h",
        ConditionKind.PrecipitationProbability => $"probabilidad de precipitación {Range(min, max, "0")}%",
        ConditionKind.Snowfall => $"nevada {Range(min, max, "0.0")} cm/h",
        _ => kind.ToString(),
    };

    private static string Range(double min, double max, string format)
    {
        var a = Fmt(min, format);
        var b = Fmt(max, format);
        return a == b ? a : $"{a}–{b}";
    }

    private static string Fmt(double value, string format) => value.ToString(format, CultureInfo.CurrentCulture);

    /// <summary>Agrupa horas consecutivas: [10, 11, 12, 15] → "10:00–13:00, 15:00–16:00".</summary>
    private static string FormatSlots(List<DateTime> times)
    {
        var slots = new List<string>();
        var i = 0;
        while (i < times.Count)
        {
            var start = times[i];
            var end = start;
            while (i + 1 < times.Count && times[i + 1] == end.AddHours(1))
                end = times[++i];
            slots.Add($"{start:HH:mm}–{end.AddHours(1):HH:mm}");
            i++;
        }
        return string.Join(", ", slots);
    }
}
