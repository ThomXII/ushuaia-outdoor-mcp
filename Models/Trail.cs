namespace UshuaiaOutdoor.Models;

/// <summary>Una ruta del catálogo local (Data/trails.json).</summary>
public record Trail(
    string Id,
    string Name,
    string Type,              // "trekking" | "running" | "montanismo"
    string Zone,
    double DistanceKm,
    int ElevationGainM,
    int MaxElevationM,
    double DurationH,
    string Difficulty,
    double Lat,
    double Lon,
    bool Exposed,             // tramo expuesto al viento (cumbres, filos, glaciares)
    string Notes,
    bool Approximate          // true = datos aproximados, falta verificarlos
);
