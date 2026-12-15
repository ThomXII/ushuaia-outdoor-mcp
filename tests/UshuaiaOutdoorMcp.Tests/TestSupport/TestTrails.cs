using UshuaiaOutdoor.Models;

namespace UshuaiaOutdoorMcp.Tests.TestSupport;

/// <summary>Rutas armadas en código para los tests del evaluador (variantes con <c>with</c>).</summary>
public static class TestTrails
{
    /// <summary>Ruta reparada del viento, de 3 h y con datos verificados: no suma advertencias propias.</summary>
    public static Trail Sheltered { get; } = new(
        Id: "valle-de-prueba",
        Name: "Valle de Prueba",
        Type: TrailType.Trekking,
        Zone: "Zona de prueba",
        DistanceKm: 8,
        ElevationGainM: 300,
        MaxElevationM: 500,
        DurationH: 3,
        Difficulty: TrailDifficulty.Media,
        Lat: -54.8,
        Lon: -68.3,
        Exposed: false,
        Notes: "",
        Approximate: false);

    /// <summary>La misma ruta, pero con tramos expuestos al viento (umbrales de ráfagas 10 km/h más bajos).</summary>
    public static Trail Exposed { get; } = Sheltered with { Id = "cumbre-de-prueba", Name = "Cumbre de Prueba", Exposed = true };
}
