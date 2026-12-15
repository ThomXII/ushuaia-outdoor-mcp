using System.Net;
using Polly.CircuitBreaker;
using Polly.Timeout;
using UshuaiaOutdoor.Services;
using UshuaiaOutdoorMcp.Tests.TestSupport;

namespace UshuaiaOutdoorMcp.Tests.Services;

/// <summary>
/// Cliente de Open-Meteo contra un <see cref="FakeOpenMeteo"/>: qué URL arma, cómo lee la respuesta y cómo
/// traduce cada falla a una <see cref="WeatherServiceException"/> con mensaje claro.
/// </summary>
public class OpenMeteoClientTests
{
    private static readonly DateOnly Day = new(2026, 12, 15);
    private const double Lat = -54.671, Lon = -68.155;

    private static Task<Forecast> GetForecast(FakeOpenMeteo fake, int? elevationM = 450, CancellationToken ct = default) =>
        fake.CreateClient().GetForecastAsync(Lat, Lon, Day, Day.AddDays(2), elevationM, ct);

    // ---- URL ----

    [Fact]
    public async Task Coordinates_use_a_decimal_point_even_when_the_culture_uses_a_comma()
    {
        using var _ = CultureScope.Argentina(); // en es-AR, (-54.671).ToString() da "-54,671"
        var fake = FakeOpenMeteo.RespondingWithFixture(TestFiles.OpenMeteoLagunaEsmeralda);

        await GetForecast(fake);

        fake.LastQuery.ShouldStartWith("latitude=-54.671&longitude=-68.155&");
    }

    [Fact]
    public async Task Requests_the_date_range_in_ushuaia_time_with_wind_in_kmh()
    {
        var fake = FakeOpenMeteo.RespondingWithFixture(TestFiles.OpenMeteoLagunaEsmeralda);

        await GetForecast(fake);

        fake.Requests.ShouldHaveSingleItem().AbsolutePath.ShouldBe("/v1/forecast");
        fake.LastQuery.ShouldContain("&start_date=2026-12-15&end_date=2026-12-17");
        fake.LastQuery.ShouldContain("&timezone=America%2FArgentina%2FUshuaia");
        fake.LastQuery.ShouldContain("&wind_speed_unit=kmh");
        fake.LastQuery.ShouldContain("wind_gusts_10m");
        fake.LastQuery.ShouldContain("sunrise,sunset");
    }

    [Fact]
    public async Task Sends_the_elevation_when_one_is_given()
    {
        var fake = FakeOpenMeteo.RespondingWithFixture(TestFiles.OpenMeteoLagunaEsmeralda);

        await GetForecast(fake, elevationM: 450);

        fake.LastQuery.ShouldEndWith("&elevation=450");
    }

    [Fact]
    public async Task Omits_the_elevation_when_none_is_given_so_open_meteo_uses_the_terrain_height()
    {
        var fake = FakeOpenMeteo.RespondingWithFixture(TestFiles.OpenMeteoLagunaEsmeralda);

        await GetForecast(fake, elevationM: null);

        fake.LastQuery.ShouldNotContain("elevation");
    }

    // ---- Respuesta ----

    [Fact]
    public async Task Deserializes_a_real_open_meteo_response()
    {
        var fake = FakeOpenMeteo.RespondingWithFixture(TestFiles.OpenMeteoLagunaEsmeralda);

        var forecast = await GetForecast(fake);

        forecast.Elevation.ShouldBe(450);

        var h = forecast.Hourly;
        h.Time.Length.ShouldBe(24);
        h.Time[16].ShouldBe("2026-12-15T16:00");
        h.Temperature[16].ShouldBe(4.6);
        h.ApparentTemperature[16].ShouldBe(0.6);
        h.PrecipitationProbability[16].ShouldBe(100);
        h.Precipitation[16].ShouldBe(3.0);
        h.Snowfall[16].ShouldBe(0.0);
        h.WindSpeed[16].ShouldBe(17.6);
        h.WindGusts[16].ShouldBe(44.3);
        h.WeatherCode[16].ShouldBe(81);

        var d = forecast.Daily;
        d.Time.ShouldBe(["2026-12-15"]);
        d.Sunrise.ShouldBe(["2026-12-15T04:50"]);
        d.Sunset.ShouldBe(["2026-12-15T22:05"]);
        d.DaylightDurationSeconds.ShouldBe([62078.7]);
        d.TempMax.ShouldBe([12.0]);
        d.TempMin.ShouldBe([1.4]);
        d.PrecipitationSum.ShouldBe([8.2]);
        d.PrecipitationProbabilityMax.ShouldBe([100]);
        d.WindGustsMax.ShouldBe([76.7]);
    }

    // ---- Errores: siempre una WeatherServiceException con mensaje para el modelo ----

    [Theory]
    [InlineData(HttpStatusCode.InternalServerError)]
    [InlineData(HttpStatusCode.BadGateway)]
    [InlineData(HttpStatusCode.ServiceUnavailable)]
    public async Task A_server_error_is_reported_as_unavailable(HttpStatusCode status)
    {
        var fake = FakeOpenMeteo.RespondingWith(status, "upstream caído", "text/plain");

        var ex = await Should.ThrowAsync<WeatherServiceException>(() => GetForecast(fake));

        ex.Kind.ShouldBe(WeatherErrorKind.Unavailable);
        ex.Message.ShouldStartWith("El servicio de clima (Open-Meteo) no respondió. Probá de nuevo en unos minutos.");
    }

    [Fact]
    public async Task Too_many_requests_is_reported_as_rate_limited()
    {
        var fake = FakeOpenMeteo.RespondingWith(HttpStatusCode.TooManyRequests, """{"error":true,"reason":"Too many"}""");

        var ex = await Should.ThrowAsync<WeatherServiceException>(() => GetForecast(fake));

        ex.Kind.ShouldBe(WeatherErrorKind.RateLimited);
        ex.Message.ShouldContain("Esperá un par de minutos");
    }

    [Fact]
    public async Task A_bad_request_is_reported_as_rejected_with_its_status_code_and_no_retry_advice()
    {
        var fake = FakeOpenMeteo.RespondingWith(HttpStatusCode.BadRequest,
            $$"""{"error":true,"reason":"{{new string('x', 2000)}}"}""");

        var ex = await Should.ThrowAsync<WeatherServiceException>(() => GetForecast(fake));

        ex.Kind.ShouldBe(WeatherErrorKind.Rejected);
        ex.Message.ShouldBe(
            "El servicio de clima (Open-Meteo) rechazó la consulta (HTTP 400). " +
            "Revisá coordenadas, altura y fecha; reintentar con los mismos datos no va a funcionar.");
    }

    [Theory]
    [InlineData("""{"hourly": [1, 2""", "application/json")]                     // JSON cortado
    [InlineData("""{"elevation": "alto"}""", "application/json")]                 // tipo inesperado
    [InlineData("""{"elevation": 450}""", "application/json")]                    // faltan hourly/daily
    [InlineData("<html><body>502 Bad Gateway</body></html>", "text/html")]        // HTML de un proxy con 200
    public async Task A_response_that_is_not_a_usable_forecast_is_reported_as_invalid(string body, string mediaType)
    {
        var fake = FakeOpenMeteo.RespondingWith(HttpStatusCode.OK, body, mediaType);

        var ex = await Should.ThrowAsync<WeatherServiceException>(() => GetForecast(fake));

        ex.Kind.ShouldBe(WeatherErrorKind.InvalidResponse);
        ex.Message.ShouldStartWith("El servicio de clima (Open-Meteo) devolvió una respuesta que no se pudo interpretar.");
    }

    public static TheoryData<string, Exception> NetworkFailures => new()
    {
        { "sin conexión / DNS", new HttpRequestException("No such host is known.") },
        { "timeout de Polly", new TimeoutRejectedException() },
        { "circuit breaker abierto", new BrokenCircuitException() },
    };

    [Theory]
    [MemberData(nameof(NetworkFailures))]
    public async Task Network_failures_and_timeouts_are_reported_as_unavailable_keeping_the_original_error(
        string scenario, Exception failure)
    {
        var fake = FakeOpenMeteo.Throwing(failure);

        var ex = await Should.ThrowAsync<WeatherServiceException>(() => GetForecast(fake), scenario);

        ex.Kind.ShouldBe(WeatherErrorKind.Unavailable);
        ex.InnerException.ShouldBeSameAs(failure);
    }

    [Fact]
    public async Task An_http_client_timeout_is_reported_as_unavailable()
    {
        var fake = FakeOpenMeteo.NeverResponding();
        var client = fake.CreateClient(timeout: TimeSpan.FromMilliseconds(50));

        var ex = await Should.ThrowAsync<WeatherServiceException>(
            () => client.GetForecastAsync(Lat, Lon, Day, Day, elevationM: null));

        ex.Kind.ShouldBe(WeatherErrorKind.Unavailable);
        ex.InnerException.ShouldBeOfType<TaskCanceledException>();
    }

    [Fact]
    public async Task A_cancellation_requested_by_the_caller_is_not_turned_into_a_weather_error()
    {
        using var cts = new CancellationTokenSource();
        cts.Cancel();
        var fake = FakeOpenMeteo.RespondingWithFixture(TestFiles.OpenMeteoLagunaEsmeralda);

        // Se propaga tal cual (el cliente MCP mandó notifications/cancelled): no es una falla del servicio.
        await Should.ThrowAsync<OperationCanceledException>(() => GetForecast(fake, ct: cts.Token));
    }

    [Fact]
    public void Weather_service_errors_are_mcp_exceptions_so_the_model_sees_the_message()
    {
        WeatherServiceException.Unavailable().ShouldBeAssignableTo<ModelContextProtocol.McpException>();
    }

    // ---- Códigos WMO ----

    [Theory]
    [InlineData(0, "despejado")]
    [InlineData(2, "parcialmente nublado")]
    [InlineData(3, "nublado")]
    [InlineData(45, "niebla")]
    [InlineData(53, "llovizna")]
    [InlineData(63, "lluvia")]
    [InlineData(75, "nieve")]
    [InlineData(81, "chaparrones")]
    [InlineData(86, "chaparrones de nieve")]
    [InlineData(95, "tormenta")]
    [InlineData(4, "sin dato")]
    [InlineData(null, "sin dato")]
    public void Weather_codes_are_translated_to_spanish(int? code, string expected)
    {
        WeatherCodes.Describe(code).ShouldBe(expected);
    }
}
