using UshuaiaOutdoor.Services;
using UshuaiaOutdoorMcp.Tests.TestSupport;

namespace UshuaiaOutdoorMcp.Tests.Services;

/// <summary>
/// Evaluación de un día completo (<see cref="ConditionsEvaluator.Evaluate"/>): qué horas cuentan como "de luz",
/// qué ventana elige la ventana deslizante y qué advertencias arma.
/// Salvo que el test diga otra cosa: sol de 06:00 a 21:00 (horas de luz 06:00–20:00) y ruta de 3 h.
/// </summary>
public class ConditionsEvaluatorWindowTests
{
    private static readonly DateOnly Day = new(2026, 12, 20);
    private readonly ConditionsEvaluator _evaluator = new();

    private static DateTime At(int hour, int minute = 0) => Day.ToDateTime(new TimeOnly(hour, minute));

    [Fact]
    public void A_calm_day_is_green_and_the_window_starts_at_the_first_daylight_hour()
    {
        var forecast = ForecastBuilder.For(Day).Build();

        var result = _evaluator.Evaluate(forecast, TestTrails.Sheltered, Day);

        result.Overall.ShouldBe(Level.Verde);
        result.WindowStart.ShouldBe(At(6));
        result.WindowEnd.ShouldBe(At(9));
        result.Sunrise.ShouldBe(At(6));
        result.Sunset.ShouldBe(At(21));
        result.Warnings.ShouldBeEmpty();
    }

    [Fact]
    public void The_window_can_start_up_to_45_minutes_before_sunrise()
    {
        var forecast = ForecastBuilder.For(Day).WithDaylight(new TimeOnly(6, 40), new TimeOnly(21, 0)).Build();

        var result = _evaluator.Evaluate(forecast, TestTrails.Sheltered, Day);

        result.WindowStart.ShouldBe(At(6));
    }

    [Fact]
    public void Prefers_a_window_without_red_hours_even_if_it_has_more_yellow_hours()
    {
        // Ruta de 2 h y solo 4 horas de luz (06–09). Ventanas posibles:
        // 06–08: 1 roja + 0 amarillas · 07–09: 1 roja + 1 amarilla · 08–10: 0 rojas + 2 amarillas  ← gana
        var trail = TestTrails.Sheltered with { DurationH = 2 };
        var forecast = ForecastBuilder.For(Day)
            .WithDaylight(new TimeOnly(6, 0), new TimeOnly(10, 0))
            .At(7, gusts: 80)
            .Between(8, 9, gusts: 50)
            .Build();

        var result = _evaluator.Evaluate(forecast, trail, Day);

        result.WindowStart.ShouldBe(At(8));
        result.WindowEnd.ShouldBe(At(10));
        result.Overall.ShouldBe(Level.Amarillo);
    }

    [Fact]
    public void Among_windows_without_red_hours_picks_the_one_with_fewer_yellow_hours()
    {
        var forecast = ForecastBuilder.For(Day).Between(6, 9, gusts: 50).Build();

        var result = _evaluator.Evaluate(forecast, TestTrails.Sheltered, Day);

        result.WindowStart.ShouldBe(At(10));
        result.WindowEnd.ShouldBe(At(13));
        result.Overall.ShouldBe(Level.Verde);
    }

    [Fact]
    public void When_several_windows_are_equally_good_picks_the_earliest()
    {
        // 06–08 y 09–20 están igual de calmas; la amarilla de las 08 corta el día en dos.
        var trail = TestTrails.Sheltered with { DurationH = 2 };
        var forecast = ForecastBuilder.For(Day).At(8, gusts: 50).Build();

        var result = _evaluator.Evaluate(forecast, trail, Day);

        result.WindowStart.ShouldBe(At(6));
        result.WindowEnd.ShouldBe(At(8));
    }

    [Fact]
    public void When_every_window_has_a_red_hour_the_day_is_red_and_says_there_is_no_safe_window()
    {
        var forecast = ForecastBuilder.For(Day).Between(0, 23, gusts: 80).Build();

        var result = _evaluator.Evaluate(forecast, TestTrails.Sheltered, Day);

        result.Overall.ShouldBe(Level.Rojo);
        result.Warnings[0].ShouldBe(
            "No hay una ventana segura para esta ruta en este día. Mejor elegir otra fecha o una ruta menos expuesta.");
    }

    [Fact]
    public void The_same_wind_is_green_on_a_sheltered_trail_and_yellow_on_an_exposed_one()
    {
        var forecast = ForecastBuilder.For(Day).Between(0, 23, gusts: 40).Build();

        _evaluator.Evaluate(forecast, TestTrails.Sheltered, Day).Overall.ShouldBe(Level.Verde);
        _evaluator.Evaluate(forecast, TestTrails.Exposed, Day).Overall.ShouldBe(Level.Amarillo);
    }

    [Fact]
    public void Fewer_daylight_hours_than_the_trail_duration_is_red_with_no_window()
    {
        // Sol de 10:00 a 13:00 → horas de luz 10, 11 y 12 (3 h) para una ruta de 4 h.
        var trail = TestTrails.Sheltered with { DurationH = 4 };
        var forecast = ForecastBuilder.For(Day).WithDaylight(new TimeOnly(10, 0), new TimeOnly(13, 0)).Build();

        var result = _evaluator.Evaluate(forecast, trail, Day);

        result.Overall.ShouldBe(Level.Rojo);
        result.WindowStart.ShouldBeNull();
        result.WindowEnd.ShouldBeNull();
        result.Warnings.ShouldBe(["Hay menos horas de luz (3 h) que la duración estimada de la ruta (4 h)."]);
    }

    [Fact]
    public void A_fractional_duration_needs_the_next_whole_hour_of_daylight()
    {
        using var _ = CultureScope.Argentina();
        var trail = TestTrails.Sheltered with { DurationH = 3.5 };
        var forecast = ForecastBuilder.For(Day).WithDaylight(new TimeOnly(10, 0), new TimeOnly(13, 0)).Build();

        var result = _evaluator.Evaluate(forecast, trail, Day);

        result.Overall.ShouldBe(Level.Rojo);
        result.Warnings.ShouldBe(["Hay menos horas de luz (3 h) que la duración estimada de la ruta (3,5 h)."]);
    }

    [Fact]
    public void Warns_to_bring_a_headlamp_when_the_window_ends_in_the_last_hour_before_sunset()
    {
        // Hasta las 17 está rojo: la única ventana de 3 h es 18:00–21:00, justo al atardecer.
        var forecast = ForecastBuilder.For(Day).Between(0, 17, gusts: 80).Build();

        var result = _evaluator.Evaluate(forecast, TestTrails.Sheltered, Day);

        result.WindowStart.ShouldBe(At(18));
        result.WindowEnd.ShouldBe(At(21));
        result.Overall.ShouldBe(Level.Verde);
        result.Warnings.ShouldBe(["Terminarías cerca del atardecer (21:00). Llevá frontal."]);
    }

    [Fact]
    public void Ending_exactly_one_hour_before_sunset_does_not_warn_about_the_headlamp()
    {
        var forecast = ForecastBuilder.For(Day).Between(0, 16, gusts: 80).Build();

        var result = _evaluator.Evaluate(forecast, TestTrails.Sheltered, Day);

        result.WindowEnd.ShouldBe(At(20));
        result.Warnings.ShouldBeEmpty();
    }

    [Fact]
    public void Warns_when_the_trail_data_is_approximate()
    {
        var trail = TestTrails.Sheltered with { Approximate = true };

        var result = _evaluator.Evaluate(ForecastBuilder.For(Day).Build(), trail, Day);

        result.Warnings.ShouldBe(["Los datos de esta ruta son aproximados: verificá distancia y desnivel."]);
    }

    [Fact]
    public void Repeated_hourly_conditions_become_one_warning_with_the_value_range_and_time_slot()
    {
        // Llueve probable todo el día: todas las ventanas tienen 3 amarillas, gana la primera (06–09).
        var forecast = ForecastBuilder.For(Day)
            .Between(0, 23, rainProbability: 90)
            .At(6, rainProbability: 74)
            .At(7, rainProbability: 80)
            .At(8, rainProbability: 100)
            .Build();

        var result = _evaluator.Evaluate(forecast, TestTrails.Sheltered, Day);

        result.Overall.ShouldBe(Level.Amarillo);
        result.Warnings.ShouldBe(["probabilidad de precipitación 74–100% (06:00–09:00)"]);
    }

    [Fact]
    public void Only_the_hours_inside_the_chosen_window_generate_warnings()
    {
        // Ráfagas fuertes a la mañana temprano y nieve a la tarde: la ventana elegida (10–13) no toca ninguna.
        var forecast = ForecastBuilder.For(Day)
            .Between(6, 9, gusts: 50)
            .Between(13, 20, snowCm: 1)
            .Build();

        var result = _evaluator.Evaluate(forecast, TestTrails.Sheltered, Day);

        result.WindowStart.ShouldBe(At(10));
        result.Warnings.ShouldBeEmpty();
    }

    [Fact]
    public void Warnings_come_in_order_no_safe_window_then_conditions_then_sunset_then_approximate_data()
    {
        using var _ = CultureScope.Argentina();
        var trail = TestTrails.Sheltered with { Approximate = true };
        // Sol de 10:00 a 13:00 y ruta de 3 h: la única ventana posible es 10:00–13:00.
        var forecast = ForecastBuilder.For(Day)
            .WithDaylight(new TimeOnly(10, 0), new TimeOnly(13, 0))
            .Between(0, 23, gusts: 75)
            .At(11, snowCm: 0.5)
            .Build();

        var result = _evaluator.Evaluate(forecast, trail, Day);

        result.Warnings.ShouldBe([
            "No hay una ventana segura para esta ruta en este día. Mejor elegir otra fecha o una ruta menos expuesta.",
            "ráfagas de 75 km/h (10:00–13:00)",
            "nevada 0,5 cm/h (11:00–12:00)",
            "Terminarías cerca del atardecer (13:00). Llevá frontal.",
            "Los datos de esta ruta son aproximados: verificá distancia y desnivel.",
        ]);
    }

    [Fact]
    public void Throws_when_the_forecast_does_not_include_the_requested_date()
    {
        var forecast = ForecastBuilder.For(Day).Build();

        var ex = Should.Throw<ArgumentException>(() => _evaluator.Evaluate(forecast, TestTrails.Sheltered, Day.AddDays(1)));

        ex.Message.ShouldBe("No hay pronóstico para 2026-12-21.");
    }
}
