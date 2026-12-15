using UshuaiaOutdoor.Services;
using UshuaiaOutdoorMcp.Tests.TestSupport;

namespace UshuaiaOutdoorMcp.Tests.Services;

/// <summary>
/// Agrupamiento de advertencias (Etapa 2): una línea por tipo de condición, con el rango de valores y las
/// franjas horarias, en vez de una línea por hora.
/// </summary>
public class WarningGrouperTests
{
    private static HourCheck Hour(int hour, params Condition[] conditions) => new(
        new DateTime(2026, 12, 20, hour, 0, 0),
        conditions.Length == 0 ? Level.Verde : conditions.Max(c => c.Level),
        [.. conditions]);

    private static Condition Gust(double kmh) => new(ConditionKind.Gusts, kmh >= 70 ? Level.Rojo : Level.Amarillo, kmh);
    private static Condition FeelsLike(double celsius) => new(ConditionKind.ApparentTemperature, Level.Amarillo, celsius);
    private static Condition RainProbability(int percent) => new(ConditionKind.PrecipitationProbability, Level.Amarillo, percent);
    private static Condition HeavyRain(double mm) => new(ConditionKind.HeavyPrecipitation, Level.Rojo, mm);
    private static Condition Snow(double cm) => new(ConditionKind.Snowfall, Level.Amarillo, cm);

    [Fact]
    public void Hours_without_conditions_produce_no_warnings()
    {
        WarningGrouper.Summarize([Hour(10), Hour(11)]).ShouldBeEmpty();
    }

    [Fact]
    public void Consecutive_hours_merge_into_one_line_with_the_value_range_and_a_single_time_slot()
    {
        var summary = WarningGrouper.Summarize([
            Hour(15, RainProbability(91)),
            Hour(16, RainProbability(95)),
            Hour(17, RainProbability(92)),
        ]);

        summary.ShouldBe(["probabilidad de precipitación 91–95% (15:00–18:00)"]);
    }

    [Fact]
    public void A_condition_that_stops_and_comes_back_gets_one_slot_per_stretch()
    {
        var summary = WarningGrouper.Summarize([
            Hour(10, Gust(50)), Hour(11, Gust(55)), Hour(12, Gust(58)),
            Hour(13), Hour(14),
            Hour(15, Gust(52)),
        ]);

        summary.ShouldBe(["ráfagas de 50–58 km/h (10:00–13:00, 15:00–16:00)"]);
    }

    [Fact]
    public void Hours_given_out_of_order_are_sorted_before_building_the_slots()
    {
        var summary = WarningGrouper.Summarize([Hour(12, Gust(50)), Hour(10, Gust(50)), Hour(11, Gust(50))]);

        summary.ShouldBe(["ráfagas de 50 km/h (10:00–13:00)"]);
    }

    [Fact]
    public void Values_that_round_to_the_same_number_show_a_single_value_instead_of_a_range()
    {
        var summary = WarningGrouper.Summarize([Hour(10, Gust(45.2)), Hour(11, Gust(45.4))]);

        summary.ShouldBe(["ráfagas de 45 km/h (10:00–12:00)"]);
    }

    [Fact]
    public void Apparent_temperature_is_written_from_coldest_to_warmest()
    {
        var summary = WarningGrouper.Summarize([Hour(6, FeelsLike(-5)), Hour(7, FeelsLike(-9))]);

        summary.ShouldBe(["sensación térmica de -9 a -5 °C (06:00–08:00)"]);
    }

    [Fact]
    public void A_single_apparent_temperature_value_has_no_range()
    {
        var summary = WarningGrouper.Summarize([Hour(6, FeelsLike(-5))]);

        summary.ShouldBe(["sensación térmica -5 °C (06:00–07:00)"]);
    }

    [Fact]
    public void Rain_and_snow_amounts_use_one_decimal_with_the_current_culture_separator()
    {
        using var _ = CultureScope.Argentina();

        var summary = WarningGrouper.Summarize([
            Hour(14, HeavyRain(3.5), Snow(0.2)),
            Hour(15, HeavyRain(4)),
        ]);

        summary.ShouldBe([
            "precipitación fuerte 3,5–4,0 mm/h (14:00–16:00)",
            "nevada 0,2 cm/h (14:00–15:00)",
        ]);
    }

    [Fact]
    public void Each_condition_type_gets_its_own_line_in_a_fixed_order_gusts_cold_rain_probability_snow()
    {
        var summary = WarningGrouper.Summarize([
            Hour(9, Snow(1)),
            Hour(10, RainProbability(70), FeelsLike(-6)),
            Hour(11, Gust(48)),
        ]);

        summary.Count.ShouldBe(4);
        summary[0].ShouldStartWith("ráfagas");
        summary[1].ShouldStartWith("sensación térmica");
        summary[2].ShouldStartWith("probabilidad de precipitación");
        summary[3].ShouldStartWith("nevada");
    }
}
