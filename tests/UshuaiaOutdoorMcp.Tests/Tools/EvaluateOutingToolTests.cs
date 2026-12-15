using ModelContextProtocol;
using UshuaiaOutdoor.Tools;
using UshuaiaOutdoorMcp.Tests.TestSupport;

namespace UshuaiaOutdoorMcp.Tests.Tools;

/// <summary>
/// Tool <c>evaluar_salida</c> de punta a punta: validación de argumentos → Open-Meteo (falso) → semáforo → texto.
/// Los errores esperables son <see cref="McpException"/>: el filtro de tools/call los devuelve al modelo con isError = true.
/// </summary>
public class EvaluateOutingToolTests
{
    private static Task<string> Evaluate(ToolTestContext ctx, string ruta, string? fecha = null) =>
        WeatherTools.EvaluateOuting(ctx.Trails, ctx.Meteo, ctx.Evaluator, ctx.Clock, ruta, fecha);

    private static string[] Lines(string text) => text.ReplaceLineEndings("\n").TrimEnd('\n').Split('\n');

    [Fact]
    public async Task Returns_the_traffic_light_the_best_window_and_grouped_warnings()
    {
        using var _ = CultureScope.Argentina();
        var ctx = new ToolTestContext();

        var output = await Evaluate(ctx, "laguna-esmeralda", "2026-12-15");

        // Fixture real: ráfagas de 60–77 km/h casi todo el día y lluvia fuerte a las 16.
        // La ruta (4 h, no expuesta) tiene ventanas sin rojas solo con amarillas: gana la primera, 06–10.
        Lines(output).ShouldBe([
            "Laguna Esmeralda · 2026-12-15 → AMARILLO",
            "Luz: 04:50 a 22:05 · duración estimada 4 h",
            "Mejor ventana: 06:00 a 10:00",
            "- ráfagas de 61–66 km/h (06:00–10:00)",
            "- probabilidad de precipitación 73% (06:00–07:00)",
            "- Los datos de esta ruta son aproximados: verificá distancia y desnivel.",
            "Recordá: es una guía orientativa. Avisá a alguien tu itinerario y consultá fuentes oficiales.",
        ]);
    }

    [Fact]
    public async Task Asks_open_meteo_for_that_single_day_at_the_trail_max_elevation()
    {
        var ctx = new ToolTestContext();

        await Evaluate(ctx, "laguna-esmeralda", "2026-12-15");

        ctx.OpenMeteo.LastQuery.ShouldStartWith("latitude=-54.671&longitude=-68.155&");
        ctx.OpenMeteo.LastQuery.ShouldContain("&start_date=2026-12-15&end_date=2026-12-15&elevation=450");
    }

    [Fact]
    public async Task Accepts_part_of_the_trail_name_instead_of_the_id()
    {
        var ctx = new ToolTestContext();

        var output = await Evaluate(ctx, "esmeralda", "2026-12-15");

        output.ShouldStartWith("Laguna Esmeralda · 2026-12-15");
    }

    [Fact]
    public async Task Without_a_date_evaluates_today_in_ushuaia_even_if_it_is_already_tomorrow_in_utc()
    {
        var ctx = new ToolTestContext();
        ctx.Clock.SetUtcNow(new DateTimeOffset(2026, 12, 16, 1, 0, 0, TimeSpan.Zero)); // 15/12 22:00 en Ushuaia

        await Evaluate(ctx, "laguna-esmeralda", fecha: null);

        ctx.OpenMeteo.LastQuery.ShouldContain("&start_date=2026-12-15&end_date=2026-12-15");
    }

    [Theory]
    [InlineData("15/12/2026")]
    [InlineData("2026-12-32")]
    [InlineData("2026-12-15T10:00")]
    [InlineData("mañana")]
    public async Task Rejects_a_date_that_is_not_yyyy_MM_dd_without_calling_open_meteo(string fecha)
    {
        var ctx = new ToolTestContext();

        var ex = await Should.ThrowAsync<McpException>(() => Evaluate(ctx, "laguna-esmeralda", fecha));

        ex.Message.ShouldBe(
            $"La fecha '{fecha}' no es válida. Usá el formato yyyy-MM-dd (por ejemplo 2026-12-15) o dejala vacía para hoy.");
        ctx.OpenMeteo.Requests.ShouldBeEmpty();
    }

    [Theory]
    [InlineData("2026-12-14")] // ayer
    [InlineData("2026-12-30")] // hoy + 15
    [InlineData("2027-12-15")]
    public async Task Rejects_a_date_outside_the_forecast_range_without_calling_open_meteo(string fecha)
    {
        var ctx = new ToolTestContext();

        var ex = await Should.ThrowAsync<McpException>(() => Evaluate(ctx, "laguna-esmeralda", fecha));

        ex.Message.ShouldBe(
            $"La fecha {fecha} está fuera de rango: solo hay pronóstico desde hoy (2026-12-15) " +
            "hasta 2026-12-29, en hora de Ushuaia.");
        ctx.OpenMeteo.Requests.ShouldBeEmpty();
    }

    [Fact]
    public async Task Rejects_an_unknown_trail_and_points_to_listar_rutas()
    {
        var ctx = new ToolTestContext();

        var ex = await Should.ThrowAsync<McpException>(() => Evaluate(ctx, "aconcagua", "2026-12-15"));

        ex.Message.ShouldBe("No encontré la ruta 'aconcagua'. Usá listar_rutas para ver los ids disponibles.");
        ctx.OpenMeteo.Requests.ShouldBeEmpty();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Rejects_an_empty_trail(string ruta)
    {
        var ctx = new ToolTestContext();

        var ex = await Should.ThrowAsync<McpException>(() => Evaluate(ctx, ruta, "2026-12-15"));

        ex.Message.ShouldBe("Falta el parámetro 'ruta'. Usá listar_rutas para ver los ids disponibles.");
    }

    [Fact]
    public async Task When_open_meteo_is_down_returns_the_clear_spanish_message()
    {
        var ctx = ToolTestContext.WithOpenMeteoDown();

        var ex = await Should.ThrowAsync<McpException>(() => Evaluate(ctx, "laguna-esmeralda", "2026-12-15"));

        ex.Message.ShouldBe(
            "El servicio de clima (Open-Meteo) no respondió. Probá de nuevo en unos minutos. " +
            "Mientras tanto, listar_rutas y detalle_ruta siguen funcionando porque no dependen del clima.");
    }
}
