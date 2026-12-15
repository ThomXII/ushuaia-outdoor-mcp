using ModelContextProtocol;
using UshuaiaOutdoor.Tools;
using UshuaiaOutdoorMcp.Tests.TestSupport;

namespace UshuaiaOutdoorMcp.Tests.Tools;

/// <summary>Tools <c>pronostico_ruta</c> (día por día) y <c>pronostico_por_hora</c> (cualquier coordenada).</summary>
public class ForecastToolsTests
{
    private const string OpenMeteoDownMessage =
        "El servicio de clima (Open-Meteo) no respondió. Probá de nuevo en unos minutos. " +
        "Mientras tanto, listar_rutas y detalle_ruta siguen funcionando porque no dependen del clima.";

    private static string[] Lines(string text) => text.ReplaceLineEndings("\n").TrimEnd('\n').Split('\n');

    // ---- pronostico_ruta ----

    private static Task<string> TrailForecast(ToolTestContext ctx, string ruta, int dias = 3) =>
        WeatherTools.TrailForecast(ctx.Trails, ctx.Meteo, ctx.Clock, ruta, dias);

    [Fact]
    public async Task Trail_forecast_summarizes_each_day_at_the_trail_max_elevation()
    {
        using var _ = CultureScope.Argentina();
        var ctx = new ToolTestContext();

        var output = await TrailForecast(ctx, "laguna-esmeralda", dias: 1);

        Lines(output).ShouldBe([
            "Pronóstico para Laguna Esmeralda (a 450 m):",
            "- 2026-12-15: 1° / 12° · ráfagas máx. 77 km/h · precip. 8,2 mm (100%) · sol 04:50–22:05 (17 h 14 min de luz)",
        ]);
    }

    [Theory]
    [InlineData(1, "2026-12-15")]
    [InlineData(3, "2026-12-17")]
    [InlineData(14, "2026-12-28")]
    public async Task Trail_forecast_asks_for_the_requested_number_of_days_starting_today(int dias, string lastDay)
    {
        var ctx = new ToolTestContext();

        await TrailForecast(ctx, "laguna-esmeralda", dias);

        ctx.OpenMeteo.LastQuery.ShouldContain($"&start_date=2026-12-15&end_date={lastDay}&elevation=450");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(15)]
    public async Task Trail_forecast_rejects_a_number_of_days_outside_1_to_14(int dias)
    {
        var ctx = new ToolTestContext();

        var ex = await Should.ThrowAsync<McpException>(() => TrailForecast(ctx, "laguna-esmeralda", dias));

        ex.Message.ShouldBe($"El parámetro 'dias' tiene que estar entre 1 y 14 (recibí {dias}).");
        ctx.OpenMeteo.Requests.ShouldBeEmpty();
    }

    [Fact]
    public async Task Trail_forecast_rejects_an_unknown_trail()
    {
        var ctx = new ToolTestContext();

        var ex = await Should.ThrowAsync<McpException>(() => TrailForecast(ctx, "aconcagua"));

        ex.Message.ShouldBe("No encontré la ruta 'aconcagua'. Usá listar_rutas para ver los ids disponibles.");
        ctx.OpenMeteo.Requests.ShouldBeEmpty();
    }

    [Fact]
    public async Task Trail_forecast_returns_the_clear_message_when_open_meteo_is_down()
    {
        var ctx = ToolTestContext.WithOpenMeteoDown();

        var ex = await Should.ThrowAsync<McpException>(() => TrailForecast(ctx, "laguna-esmeralda"));

        ex.Message.ShouldBe(OpenMeteoDownMessage);
    }

    // ---- pronostico_por_hora ----

    private static Task<string> HourlyForecast(ToolTestContext ctx, double lat = -54.8, double lon = -68.3,
        int? altura = null, string? fecha = null) =>
        WeatherTools.HourlyForecast(ctx.Meteo, ctx.Clock, lat, lon, altura, fecha);

    [Fact]
    public async Task Hourly_forecast_lists_every_second_hour_with_the_weather_description()
    {
        var ctx = new ToolTestContext();

        var output = await HourlyForecast(ctx, altura: 450, fecha: "2026-12-15");

        var lines = Lines(output);
        lines[0].ShouldBe("Pronóstico por hora (2026-12-15, 450 m):");
        lines.Length.ShouldBe(1 + 12);
        lines[1].ShouldBe("- 00:00: 8° (ST 5°) · nublado · viento 16 km/h, ráfagas 59 · precip. 86%");
        lines[^1].ShouldStartWith("- 22:00:");
    }

    [Fact]
    public async Task Hourly_forecast_rejects_an_invalid_date()
    {
        var ctx = new ToolTestContext();

        var ex = await Should.ThrowAsync<McpException>(() => HourlyForecast(ctx, fecha: "2026/12/15"));

        ex.Message.ShouldStartWith("La fecha '2026/12/15' no es válida.");
        ctx.OpenMeteo.Requests.ShouldBeEmpty();
    }

    [Fact]
    public async Task Hourly_forecast_rejects_a_date_outside_the_forecast_range()
    {
        var ctx = new ToolTestContext();

        var ex = await Should.ThrowAsync<McpException>(() => HourlyForecast(ctx, fecha: "2026-12-30"));

        ex.Message.ShouldStartWith("La fecha 2026-12-30 está fuera de rango");
        ctx.OpenMeteo.Requests.ShouldBeEmpty();
    }

    [Theory]
    [InlineData(-91, -68.3, "La latitud tiene que estar entre -90 y 90 (recibí -91).")]
    [InlineData(double.NaN, -68.3, "La latitud tiene que estar entre -90 y 90 (recibí NaN).")]
    [InlineData(-54.8, 181, "La longitud tiene que estar entre -180 y 180 (recibí 181).")]
    public async Task Hourly_forecast_rejects_coordinates_out_of_range(double lat, double lon, string expectedStart)
    {
        var ctx = new ToolTestContext();

        var ex = await Should.ThrowAsync<McpException>(() => HourlyForecast(ctx, lat, lon));

        ex.Message.ShouldStartWith(expectedStart);
        ctx.OpenMeteo.Requests.ShouldBeEmpty();
    }

    [Theory]
    [InlineData(-501)]
    [InlineData(9001)]
    public async Task Hourly_forecast_rejects_an_altitude_out_of_range(int altura)
    {
        var ctx = new ToolTestContext();

        var ex = await Should.ThrowAsync<McpException>(() => HourlyForecast(ctx, altura: altura));

        ex.Message.ShouldStartWith($"La altura tiene que estar entre -500 y 9000 m (recibí {altura}).");
    }

    [Fact]
    public async Task Hourly_forecast_returns_the_clear_message_when_open_meteo_is_down()
    {
        var ctx = ToolTestContext.WithOpenMeteoDown();

        var ex = await Should.ThrowAsync<McpException>(() => HourlyForecast(ctx));

        ex.Message.ShouldBe(OpenMeteoDownMessage);
    }
}
