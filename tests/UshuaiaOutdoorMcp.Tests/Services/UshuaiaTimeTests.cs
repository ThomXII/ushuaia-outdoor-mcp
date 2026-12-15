using Microsoft.Extensions.Time.Testing;
using UshuaiaOutdoor.Services;

namespace UshuaiaOutdoorMcp.Tests.Services;

/// <summary>"Hoy" se calcula en hora de Ushuaia (UTC-3) a partir del reloj inyectado, nunca con DateTime.Now.</summary>
public class UshuaiaTimeTests
{
    [Theory]
    [InlineData("2026-12-15T12:00:00Z", "2026-12-15")]
    [InlineData("2026-12-16T02:59:59Z", "2026-12-15")] // 23:59:59 en Ushuaia: todavía es el 15
    [InlineData("2026-12-16T03:00:00Z", "2026-12-16")] // 00:00 en Ushuaia
    public void Today_is_the_calendar_date_in_ushuaia_not_in_utc(string utcNow, string expectedToday)
    {
        var clock = new FakeTimeProvider(DateTimeOffset.Parse(utcNow, System.Globalization.CultureInfo.InvariantCulture));

        clock.GetTodayInUshuaia().ShouldBe(DateOnly.Parse(expectedToday, System.Globalization.CultureInfo.InvariantCulture));
    }

    [Fact]
    public void The_time_zone_is_utc_minus_3_without_daylight_saving()
    {
        UshuaiaTime.Zone.BaseUtcOffset.ShouldBe(TimeSpan.FromHours(-3));
        UshuaiaTime.Zone.IsDaylightSavingTime(new DateTime(2026, 1, 15)).ShouldBeFalse();
        UshuaiaTime.Zone.IsDaylightSavingTime(new DateTime(2026, 7, 15)).ShouldBeFalse();
    }
}
