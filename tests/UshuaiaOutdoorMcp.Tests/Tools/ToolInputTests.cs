using ModelContextProtocol;
using UshuaiaOutdoor.Tools;

namespace UshuaiaOutdoorMcp.Tests.Tools;

/// <summary>Bordes de la validación de argumentos (los mensajes completos se prueban en los tests de cada tool).</summary>
public class ToolInputTests
{
    private static readonly DateOnly Today = new(2026, 12, 15);

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void An_empty_date_means_today(string? fecha)
    {
        ToolInput.ParseDate(fecha, Today).ShouldBe(Today);
    }

    [Theory]
    [InlineData("2026-12-15", 0)]
    [InlineData(" 2026-12-16 ", 1)]
    [InlineData("2026-12-29", 14)]
    public void Accepts_dates_from_today_up_to_14_days_ahead(string fecha, int daysAhead)
    {
        ToolInput.ParseDate(fecha, Today).ShouldBe(Today.AddDays(daysAhead));
    }

    [Theory]
    [InlineData("2026-12-14")]
    [InlineData("2026-12-30")]
    public void Rejects_yesterday_and_15_days_ahead(string fecha)
    {
        Should.Throw<McpException>(() => ToolInput.ParseDate(fecha, Today)).Message.ShouldContain("fuera de rango");
    }

    [Theory]
    [InlineData(1)]
    [InlineData(14)]
    public void Accepts_1_to_14_forecast_days(int dias)
    {
        Should.NotThrow(() => ToolInput.RequireDays(dias));
    }

    [Theory]
    [InlineData(-90, -180)]
    [InlineData(90, 180)]
    [InlineData(-54.8, -68.3)]
    public void Accepts_coordinates_on_the_edges_of_the_valid_range(double lat, double lon)
    {
        Should.NotThrow(() => ToolInput.RequireCoordinates(lat, lon));
    }

    [Theory]
    [InlineData(null)]
    [InlineData(-500)]
    [InlineData(9000)]
    public void Accepts_no_altitude_or_one_between_minus_500_and_9000_m(int? altura)
    {
        Should.NotThrow(() => ToolInput.RequireAltitude(altura));
    }
}
