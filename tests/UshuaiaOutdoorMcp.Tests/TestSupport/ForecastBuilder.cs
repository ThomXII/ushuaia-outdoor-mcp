using System.Globalization;
using UshuaiaOutdoor.Services;

namespace UshuaiaOutdoorMcp.Tests.TestSupport;

/// <summary>
/// Arma un <see cref="Forecast"/> de un día (24 horas) sin escribir los arrays paralelos de Open-Meteo a mano.
/// Por defecto el día es "calmo" (todo VERDE) con sol de 06:00 a 21:00; cada test cambia solo lo que le importa:
/// <code>
/// ForecastBuilder.For(Day).Between(6, 9, gusts: 50).At(16, rainMm: 3).Build();
/// </code>
/// </summary>
public sealed class ForecastBuilder
{
    private sealed class Hour
    {
        public double? Temperature = 10, FeelsLike = 8, RainMm = 0, SnowCm = 0, WindSpeed = 10, Gusts = 20;
        public int? RainProbability = 0, WeatherCode = 1;
    }

    private readonly DateOnly _date;
    private readonly Hour[] _hours = Enumerable.Range(0, 24).Select(_ => new Hour()).ToArray();
    private TimeOnly _sunrise = new(6, 0), _sunset = new(21, 0);

    private ForecastBuilder(DateOnly date) => _date = date;

    public static ForecastBuilder For(DateOnly date) => new(date);

    public ForecastBuilder WithDaylight(TimeOnly sunrise, TimeOnly sunset)
    {
        _sunrise = sunrise;
        _sunset = sunset;
        return this;
    }

    /// <summary>Cambia los valores de una hora (0–23). Los parámetros que no se pasan quedan como estaban.</summary>
    public ForecastBuilder At(int hour, double? gusts = null, double? feelsLike = null, double? rainMm = null,
        int? rainProbability = null, double? snowCm = null) =>
        Between(hour, hour, gusts, feelsLike, rainMm, rainProbability, snowCm);

    /// <summary>Igual que <see cref="At"/>, para un rango de horas inclusivo (<paramref name="fromHour"/> a <paramref name="toHour"/>).</summary>
    public ForecastBuilder Between(int fromHour, int toHour, double? gusts = null, double? feelsLike = null,
        double? rainMm = null, int? rainProbability = null, double? snowCm = null)
    {
        for (var h = fromHour; h <= toHour; h++)
        {
            var hour = _hours[h];
            hour.Gusts = gusts ?? hour.Gusts;
            hour.FeelsLike = feelsLike ?? hour.FeelsLike;
            hour.RainMm = rainMm ?? hour.RainMm;
            hour.RainProbability = rainProbability ?? hour.RainProbability;
            hour.SnowCm = snowCm ?? hour.SnowCm;
        }
        return this;
    }

    /// <summary>Simula que Open-Meteo no trajo datos para esa hora (todos los valores en null).</summary>
    public ForecastBuilder WithMissingDataAt(int hour)
    {
        _hours[hour] = new Hour
        {
            Temperature = null, FeelsLike = null, RainMm = null, SnowCm = null, WindSpeed = null, Gusts = null,
            RainProbability = null, WeatherCode = null,
        };
        return this;
    }

    public Forecast Build()
    {
        var inv = CultureInfo.InvariantCulture;
        var day = _date.ToString("yyyy-MM-dd", inv);
        var hourly = new HourlyData(
            Time: Enumerable.Range(0, 24).Select(h => $"{day}T{h:00}:00").ToArray(),
            Temperature: _hours.Select(h => h.Temperature).ToArray(),
            ApparentTemperature: _hours.Select(h => h.FeelsLike).ToArray(),
            PrecipitationProbability: _hours.Select(h => h.RainProbability).ToArray(),
            Precipitation: _hours.Select(h => h.RainMm).ToArray(),
            Snowfall: _hours.Select(h => h.SnowCm).ToArray(),
            WindSpeed: _hours.Select(h => h.WindSpeed).ToArray(),
            WindGusts: _hours.Select(h => h.Gusts).ToArray(),
            WeatherCode: _hours.Select(h => h.WeatherCode).ToArray());

        var daily = new DailyData(
            Time: [day],
            Sunrise: [$"{day}T{_sunrise.ToString("HH:mm", inv)}"],
            Sunset: [$"{day}T{_sunset.ToString("HH:mm", inv)}"],
            DaylightDurationSeconds: [(_sunset - _sunrise).TotalSeconds],
            TempMax: [_hours.Max(h => h.Temperature)],
            TempMin: [_hours.Min(h => h.Temperature)],
            PrecipitationSum: [_hours.Sum(h => h.RainMm)],
            PrecipitationProbabilityMax: [_hours.Max(h => h.RainProbability)],
            WindGustsMax: [_hours.Max(h => h.Gusts)]);

        return new Forecast(Elevation: 500, hourly, daily);
    }
}
