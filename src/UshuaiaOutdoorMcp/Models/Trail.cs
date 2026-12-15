namespace UshuaiaOutdoor.Models;

/// <summary>
/// Una ruta del catálogo local (Data/trails.json), ya validada.
/// Se arma con <see cref="Services.TrailCatalog.Parse"/>: nunca se deserializa directo, así un dato roto
/// se reporta con la ruta y el campo en vez de explotar con un error genérico del serializador.
/// </summary>
public record Trail(
    string Id,
    string Name,
    TrailType Type,
    string Zone,
    double DistanceKm,
    int ElevationGainM,
    int MaxElevationM,
    double DurationH,
    TrailDifficulty Difficulty,
    double Lat,
    double Lon,
    bool Exposed,             // tramo expuesto al viento (cumbres, filos, glaciares)
    string Notes,
    bool Approximate          // true = datos aproximados, falta verificarlos
);

/// <summary>Tipo de actividad. En el JSON va como código: "trekking", "running" o "montanismo".</summary>
public enum TrailType
{
    Trekking,
    Running,
    Montanismo,
}

/// <summary>Dificultad. En el JSON va como etiqueta: "Baja", "Baja-Media", "Media", "Media-Alta" o "Alta".</summary>
public enum TrailDifficulty
{
    Baja,
    BajaMedia,
    Media,
    MediaAlta,
    Alta,
}

/// <summary>
/// Traducción entre los enums y los textos del JSON (que no cambian: el archivo sigue igual).
/// Un único lugar con los textos válidos, que usan el parser, los mensajes de error y las tools.
/// </summary>
public static class TrailCodes
{
    private static readonly (TrailType Type, string Code, string Label)[] Types =
    [
        (TrailType.Trekking, "trekking", "trekking"),
        (TrailType.Running, "running", "running"),
        (TrailType.Montanismo, "montanismo", "montañismo"),
    ];

    private static readonly (TrailDifficulty Difficulty, string Label)[] Difficulties =
    [
        (TrailDifficulty.Baja, "Baja"),
        (TrailDifficulty.BajaMedia, "Baja-Media"),
        (TrailDifficulty.Media, "Media"),
        (TrailDifficulty.MediaAlta, "Media-Alta"),
        (TrailDifficulty.Alta, "Alta"),
    ];

    /// <summary>Códigos válidos de tipo, en el orden del enum ("trekking, running, montanismo").</summary>
    public static IReadOnlyList<string> TypeCodes { get; } = Types.Select(t => t.Code).ToArray();

    /// <summary>Etiquetas válidas de dificultad, de menor a mayor.</summary>
    public static IReadOnlyList<string> DifficultyLabels { get; } = Difficulties.Select(d => d.Label).ToArray();

    /// <summary>Código del JSON y del filtro de <c>listar_rutas</c> (sin eñe): "montanismo".</summary>
    public static string ToCode(this TrailType type) => Types.First(t => t.Type == type).Code;

    /// <summary>Texto para mostrar: "montañismo".</summary>
    public static string ToLabel(this TrailType type) => Types.First(t => t.Type == type).Label;

    /// <summary>Etiqueta del JSON: "Baja-Media".</summary>
    public static string ToLabel(this TrailDifficulty difficulty) => Difficulties.First(d => d.Difficulty == difficulty).Label;

    /// <summary>Acepta el código ignorando mayúsculas y espacios alrededor.</summary>
    public static bool TryParseType(string? code, out TrailType type)
    {
        foreach (var t in Types)
            if (string.Equals(t.Code, code?.Trim(), StringComparison.OrdinalIgnoreCase)) { type = t.Type; return true; }
        type = default;
        return false;
    }

    /// <summary>Acepta la etiqueta ignorando mayúsculas y espacios alrededor.</summary>
    public static bool TryParseDifficulty(string? label, out TrailDifficulty difficulty)
    {
        foreach (var d in Difficulties)
            if (string.Equals(d.Label, label?.Trim(), StringComparison.OrdinalIgnoreCase)) { difficulty = d.Difficulty; return true; }
        difficulty = default;
        return false;
    }
}
