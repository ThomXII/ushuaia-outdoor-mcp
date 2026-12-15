namespace UshuaiaOutdoor.Services;

/// <summary>
/// Único lugar donde se resuelve la zona horaria de Ushuaia.
/// El "ahora" nunca se lee de DateTime.Now: siempre viene de un <see cref="TimeProvider"/> inyectado
/// (TimeProvider.System en producción, FakeTimeProvider en los tests).
/// </summary>
public static class UshuaiaTime
{
    /// <summary>
    /// Id IANA. Lo usa Open-Meteo en la URL y también .NET: desde .NET 6, en Windows
    /// FindSystemTimeZoneById acepta ids IANA (los traduce con ICU a "Argentina Standard Time").
    /// </summary>
    public const string TimeZoneId = "America/Argentina/Ushuaia";

    public static TimeZoneInfo Zone { get; } = TimeZoneInfo.FindSystemTimeZoneById(TimeZoneId);

    /// <summary>Fecha de hoy en Ushuaia según el reloj inyectado.</summary>
    public static DateOnly GetTodayInUshuaia(this TimeProvider clock) =>
        DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(clock.GetUtcNow(), Zone).DateTime);
}
