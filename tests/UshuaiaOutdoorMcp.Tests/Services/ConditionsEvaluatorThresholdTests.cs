using UshuaiaOutdoor.Models;
using UshuaiaOutdoor.Services;
using UshuaiaOutdoorMcp.Tests.TestSupport;

namespace UshuaiaOutdoorMcp.Tests.Services;

/// <summary>
/// Umbrales del semáforo para UNA hora (<see cref="ConditionsEvaluator.CheckHour"/>).
/// Cada caso prueba el valor justo debajo y justo en el umbral.
/// </summary>
public class ConditionsEvaluatorThresholdTests
{
    private static readonly DateOnly Day = new(2026, 12, 20);
    private const int Noon = 12;
    private readonly ConditionsEvaluator _evaluator = new();

    private HourCheck CheckNoon(Trail trail, Func<ForecastBuilder, ForecastBuilder> weather) =>
        _evaluator.CheckHour(weather(ForecastBuilder.For(Day)).Build().Hourly, Noon, trail);

    [Fact]
    public void A_calm_hour_is_green_with_no_conditions()
    {
        var check = CheckNoon(TestTrails.Sheltered, w => w);

        check.Level.ShouldBe(Level.Verde);
        check.Conditions.ShouldBeEmpty();
        check.Time.ShouldBe(new DateTime(2026, 12, 20, 12, 0, 0));
    }

    [Theory]
    [InlineData(44.9, Level.Verde)]
    [InlineData(45, Level.Amarillo)]
    [InlineData(69.9, Level.Amarillo)]
    [InlineData(70, Level.Rojo)]
    public void Gusts_turn_yellow_from_45_and_red_from_70_kmh_on_a_sheltered_trail(double gusts, Level expected)
    {
        var check = CheckNoon(TestTrails.Sheltered, w => w.At(Noon, gusts: gusts));

        check.Level.ShouldBe(expected);
    }

    [Theory]
    [InlineData(34.9, Level.Verde)]
    [InlineData(35, Level.Amarillo)]
    [InlineData(59.9, Level.Amarillo)]
    [InlineData(60, Level.Rojo)]
    public void Exposed_trails_are_10_kmh_stricter_with_gusts(double gusts, Level expected)
    {
        var check = CheckNoon(TestTrails.Exposed, w => w.At(Noon, gusts: gusts));

        check.Level.ShouldBe(expected);
    }

    [Fact]
    public void A_gust_is_recorded_as_a_condition_with_its_value()
    {
        var check = CheckNoon(TestTrails.Sheltered, w => w.At(Noon, gusts: 52));

        check.Conditions.ShouldBe([new Condition(ConditionKind.Gusts, Level.Amarillo, 52)]);
    }

    [Theory]
    [InlineData(-3.9, Level.Verde)]
    [InlineData(-4, Level.Amarillo)]
    [InlineData(-11.9, Level.Amarillo)]
    [InlineData(-12, Level.Rojo)]
    public void Apparent_temperature_turns_yellow_from_minus_4_and_red_from_minus_12(double feelsLike, Level expected)
    {
        var check = CheckNoon(TestTrails.Sheltered, w => w.At(Noon, feelsLike: feelsLike));

        check.Level.ShouldBe(expected);
        if (expected != Level.Verde)
            check.Conditions.ShouldBe([new Condition(ConditionKind.ApparentTemperature, expected, feelsLike)]);
    }

    [Theory]
    [InlineData(2.9, Level.Verde)]
    [InlineData(3, Level.Rojo)]
    public void Precipitation_of_3_mm_per_hour_or_more_is_red(double rainMm, Level expected)
    {
        var check = CheckNoon(TestTrails.Sheltered, w => w.At(Noon, rainMm: rainMm));

        check.Level.ShouldBe(expected);
    }

    [Theory]
    [InlineData(59, Level.Verde)]
    [InlineData(60, Level.Amarillo)]
    [InlineData(100, Level.Amarillo)]
    public void Precipitation_probability_from_60_percent_is_yellow(int probability, Level expected)
    {
        var check = CheckNoon(TestTrails.Sheltered, w => w.At(Noon, rainProbability: probability));

        check.Level.ShouldBe(expected);
    }

    [Fact]
    public void Heavy_rain_reports_only_the_millimetres_not_also_the_probability()
    {
        var check = CheckNoon(TestTrails.Sheltered, w => w.At(Noon, rainMm: 4.5, rainProbability: 95));

        check.Level.ShouldBe(Level.Rojo);
        check.Conditions.ShouldBe([new Condition(ConditionKind.HeavyPrecipitation, Level.Rojo, 4.5)]);
    }

    [Theory]
    [InlineData(0.19, Level.Verde)]
    [InlineData(0.2, Level.Amarillo)]
    [InlineData(5, Level.Amarillo)]
    public void Snowfall_from_0_2_cm_per_hour_is_yellow_but_never_red(double snowCm, Level expected)
    {
        var check = CheckNoon(TestTrails.Sheltered, w => w.At(Noon, snowCm: snowCm));

        check.Level.ShouldBe(expected);
    }

    [Fact]
    public void The_hour_takes_the_worst_level_and_keeps_every_condition()
    {
        var check = CheckNoon(TestTrails.Sheltered, w => w.At(Noon, gusts: 50, feelsLike: -13, snowCm: 1));

        check.Level.ShouldBe(Level.Rojo);
        check.Conditions.Select(c => c.Kind).ShouldBe(
            [ConditionKind.Gusts, ConditionKind.ApparentTemperature, ConditionKind.Snowfall]);
    }

    [Fact]
    public void Missing_data_from_open_meteo_counts_as_calm()
    {
        var hourly = ForecastBuilder.For(Day).WithMissingDataAt(Noon).Build().Hourly;

        var check = _evaluator.CheckHour(hourly, Noon, TestTrails.Exposed);

        check.Level.ShouldBe(Level.Verde);
        check.Conditions.ShouldBeEmpty();
    }
}
