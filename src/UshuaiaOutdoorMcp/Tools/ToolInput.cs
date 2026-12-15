using System.Globalization;
using ModelContextProtocol;
using UshuaiaOutdoor.Models;
using UshuaiaOutdoor.Services;

namespace UshuaiaOutdoor.Tools;

/// <summary>
/// Validación de los argumentos que completa el modelo. El SDK no valida rangos en runtime
/// (el JSON schema solo dice "number" o "string"), así que lo hacemos acá.
/// </summary>
/// <remarks>
/// Cada error es una <see cref="McpException"/> con un mensaje que dice qué está mal y qué valor
/// usar: llega al modelo como resultado con isError = true (ver <see cref="ToolErrorFilter"/>)
/// y le permite corregir el argumento y reintentar solo, sin inventar datos.
/// </remarks>
public static class ToolInput
{
    /// <summary>Días máximos de pronóstico (Open-Meteo da hasta 16; usamos 14 con margen).</summary>
    public const int MaxForecastDays = 14;
    public const int MinAltitudeM = -500, MaxAltitudeM = 9000;

    public static Trail RequireTrail(TrailRepository repo, string? ruta)
    {
        if (string.IsNullOrWhiteSpace(ruta))
            throw new McpException("Falta el parámetro 'ruta'. Usá listar_rutas para ver los ids disponibles.");
        return repo.Find(ruta)
            ?? throw new McpException($"No encontré la ruta '{ruta}'. Usá listar_rutas para ver los ids disponibles.");
    }

    /// <summary>
    /// Fecha opcional en formato yyyy-MM-dd, entre hoy y hoy + <see cref="MaxForecastDays"/> (hora de Ushuaia).
    /// Vacía = hoy.
    /// </summary>
    public static DateOnly ParseDate(string? fecha, DateOnly today)
    {
        if (string.IsNullOrWhiteSpace(fecha)) return today;

        if (!DateOnly.TryParseExact(fecha.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
            throw new McpException(
                $"La fecha '{fecha}' no es válida. Usá el formato yyyy-MM-dd (por ejemplo {today:yyyy-MM-dd}) o dejala vacía para hoy.");

        var last = today.AddDays(MaxForecastDays);
        if (date < today || date > last)
            throw new McpException(
                $"La fecha {date:yyyy-MM-dd} está fuera de rango: solo hay pronóstico desde hoy ({today:yyyy-MM-dd}) " +
                $"hasta {last:yyyy-MM-dd}, en hora de Ushuaia.");
        return date;
    }

    public static void RequireDays(int dias)
    {
        if (dias is < 1 or > MaxForecastDays)
            throw new McpException($"El parámetro 'dias' tiene que estar entre 1 y {MaxForecastDays} (recibí {dias}).");
    }

    public static void RequireCoordinates(double lat, double lon)
    {
        // Escrito como !(dentro del rango) para que NaN también falle.
        if (!(lat >= -90 && lat <= 90))
            throw new McpException(
                $"La latitud tiene que estar entre -90 y 90 (recibí {Fmt(lat)}). Ushuaia está en -54.8 (sur = negativo).");
        if (!(lon >= -180 && lon <= 180))
            throw new McpException(
                $"La longitud tiene que estar entre -180 y 180 (recibí {Fmt(lon)}). Ushuaia está en -68.3 (oeste = negativo).");
    }

    public static void RequireAltitude(int? altura)
    {
        if (altura is int a && (a < MinAltitudeM || a > MaxAltitudeM))
            throw new McpException(
                $"La altura tiene que estar entre {MinAltitudeM} y {MaxAltitudeM} m (recibí {a}). Dejala vacía para usar la del terreno.");
    }

    private static string Fmt(double value) => value.ToString(CultureInfo.InvariantCulture);
}
