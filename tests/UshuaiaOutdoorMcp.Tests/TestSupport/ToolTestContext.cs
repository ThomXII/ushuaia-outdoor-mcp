using Microsoft.Extensions.Time.Testing;
using UshuaiaOutdoor.Services;

namespace UshuaiaOutdoorMcp.Tests.TestSupport;

/// <summary>
/// Todo lo que el SDK de MCP le inyectaría a una tool, pero falso y controlado:
/// catálogo de prueba, Open-Meteo en memoria y un reloj fijo en el 2026-12-15 a las 10:00 de Ushuaia.
/// Las tools son métodos estáticos, así que se llaman directo pasándoles estos servicios.
/// </summary>
public sealed class ToolTestContext
{
    /// <summary>"Hoy" para todos los tests de tools (coincide con la fecha del fixture de Open-Meteo).</summary>
    public static readonly DateOnly Today = new(2026, 12, 15);

    public ToolTestContext(FakeOpenMeteo? openMeteo = null)
    {
        OpenMeteo = openMeteo ?? FakeOpenMeteo.RespondingWithFixture(TestFiles.OpenMeteoLagunaEsmeralda);
        Meteo = OpenMeteo.CreateClient();
    }

    public FakeOpenMeteo OpenMeteo { get; }
    public OpenMeteoClient Meteo { get; }
    public TrailRepository Trails { get; } = new(TestFiles.PathOf(TestFiles.Trails));
    public ConditionsEvaluator Evaluator { get; } = new();

    /// <summary>2026-12-15 10:00 en Ushuaia (13:00 UTC).</summary>
    public FakeTimeProvider Clock { get; } = new(new DateTimeOffset(2026, 12, 15, 10, 0, 0, TimeSpan.FromHours(-3)));

    public static ToolTestContext WithOpenMeteoDown() =>
        new(FakeOpenMeteo.Throwing(new HttpRequestException("No such host is known.")));
}
