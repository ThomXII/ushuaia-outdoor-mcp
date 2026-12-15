using System.Globalization;
using System.Text;
using System.Text.Json;
using UshuaiaOutdoor.Models;

namespace UshuaiaOutdoor.Services;

/// <summary>
/// Convierte el texto de trails.json en rutas validadas. Si algo está mal, junta TODOS los errores
/// (no solo el primero) y tira <see cref="TrailCatalogException"/> diciendo qué ruta y qué campo fallan.
/// </summary>
/// <remarks>
/// Validador propio en vez de DataAnnotations porque:
/// <list type="bullet">
/// <item>la regla más importante (ids repetidos) cruza rutas, y DataAnnotations valida objeto por objeto;</item>
/// <item>los mensajes tienen que nombrar la ruta (posición + id) y el campo como está en el JSON
/// (<c>lat</c>, no <c>Lat</c>), en español y con el valor recibido;</item>
/// <item>en un record posicional los atributos van con <c>[property: Range(...)]</c> y hay que llamar a
/// <c>Validator.TryValidateObject(..., validateAllProperties: true)</c> a mano: más ceremonia para ~10 reglas.</item>
/// </list>
/// Se deserializa a un DTO "crudo" (<see cref="TrailJson"/>: textos en vez de enums, números nullable) y recién
/// después de validar se arma el <see cref="Trail"/>. Así un tipo desconocido o un campo faltante se reporta
/// con la ruta y el campo, en vez de un <see cref="JsonException"/> genérico.
/// </remarks>
public static class TrailCatalog
{
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

    /// <param name="json">Contenido de trails.json.</param>
    /// <param name="source">De dónde salió (ruta del archivo), para el mensaje de error.</param>
    public static IReadOnlyList<Trail> Parse(string json, string source)
    {
        List<TrailJson?>? items;
        try
        {
            items = JsonSerializer.Deserialize<List<TrailJson?>>(json, JsonOptions);
        }
        catch (JsonException ex)
        {
            // ex.Path dice el campo ($[2].distanceKm) y LineNumber la línea (base 0). El Message del serializador
            // repite esos datos en inglés al final ("... Path: $[2].distanceKm | LineNumber: ..."): nos quedamos con la causa.
            var cause = ex.Message.Split(" Path: ")[0];
            if (cause.StartsWith("The JSON value could not be converted", StringComparison.Ordinal))
                cause = "el valor no tiene el tipo esperado (por ejemplo, texto donde va un número)";
            throw new TrailCatalogException(
                $"El catálogo de rutas '{source}' no es un JSON válido: línea {ex.LineNumber + 1}, " +
                $"en {ex.Path ?? "$"}: {cause}", []);
        }

        if (items is null || items.Count == 0)
            throw new TrailCatalogException(
                $"El catálogo de rutas '{source}' está vacío: tiene que ser una lista JSON con al menos una ruta.", []);

        var errors = Validate(items);
        if (errors.Count > 0)
            throw new TrailCatalogException(BuildMessage(source, errors), errors);

        return items.Select(t => ToTrail(t!)).ToList();
    }

    /// <summary>Aplica todas las reglas y devuelve los errores encontrados (lista vacía = catálogo válido).</summary>
    public static IReadOnlyList<TrailCatalogError> Validate(IReadOnlyList<TrailJson?> items)
    {
        var errors = new List<TrailCatalogError>();
        var firstIndexById = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        for (var i = 0; i < items.Count; i++)
        {
            var t = items[i];
            if (t is null)
            {
                errors.Add(new(i, null, "(ruta)", "es null; cada elemento de la lista tiene que ser un objeto con los datos de una ruta"));
                continue;
            }

            void Fail(string field, string problem) => errors.Add(new(i, t.Id, field, problem));

            // id: obligatorio y único. Sin distinguir mayúsculas, porque TrailRepository.Find tampoco las distingue.
            if (string.IsNullOrWhiteSpace(t.Id))
                Fail("id", "falta o está vacío");
            else if (firstIndexById.TryGetValue(t.Id.Trim(), out var first))
                Fail("id", $"'{t.Id}' está repetido (ya lo usa la ruta #{first + 1})");
            else
                firstIndexById[t.Id.Trim()] = i;

            if (string.IsNullOrWhiteSpace(t.Name))
                Fail("name", "falta o está vacío");

            if (t.Type is null)
                Fail("type", $"falta (valores válidos: {string.Join(", ", TrailCodes.TypeCodes)})");
            else if (!TrailCodes.TryParseType(t.Type, out _))
                Fail("type", $"'{t.Type}' no es un tipo válido (valores válidos: {string.Join(", ", TrailCodes.TypeCodes)})");

            if (t.Difficulty is null)
                Fail("difficulty", $"falta (valores válidos: {string.Join(", ", TrailCodes.DifficultyLabels)})");
            else if (!TrailCodes.TryParseDifficulty(t.Difficulty, out _))
                Fail("difficulty", $"'{t.Difficulty}' no es una dificultad válida (valores válidos: {string.Join(", ", TrailCodes.DifficultyLabels)})");

            CheckRange(t.Lat, "lat", -90, 90, Fail);
            CheckRange(t.Lon, "lon", -180, 180, Fail);
            CheckPositive(t.DistanceKm, "distanceKm", Fail);
            CheckPositive(t.DurationH, "durationH", Fail);

            if (t.MaxElevationM is null)
                Fail("maxElevationM", "falta");
            else if (t.MaxElevationM < 0)
                Fail("maxElevationM", $"{t.MaxElevationM} no puede ser negativo (altura máxima en metros sobre el nivel del mar)");
        }

        return errors;
    }

    private static void CheckRange(double? value, string field, double min, double max, Action<string, string> fail)
    {
        if (value is null)
            fail(field, "falta");
        else if (!(value >= min && value <= max)) // escrito así para que NaN también falle
            fail(field, $"{Format(value.Value)} está fuera de rango (tiene que estar entre {Format(min)} y {Format(max)})");
    }

    private static void CheckPositive(double? value, string field, Action<string, string> fail)
    {
        if (value is null)
            fail(field, "falta");
        else if (!(value > 0)) // ídem NaN
            fail(field, $"{Format(value.Value)} tiene que ser mayor que 0");
    }

    // Punto decimal siempre, como en el JSON (la PC está en es-AR).
    private static string Format(double value) => value.ToString(CultureInfo.InvariantCulture);

    private static string BuildMessage(string source, IReadOnlyList<TrailCatalogError> errors)
    {
        var sb = new StringBuilder()
            .Append($"El catálogo de rutas '{source}' tiene {errors.Count} ")
            .Append(errors.Count == 1 ? "error" : "errores")
            .Append("; el servidor no arranca hasta corregirlo:");
        foreach (var e in errors)
            sb.Append($"{Environment.NewLine}  - {e}");
        return sb.ToString();
    }

    private static Trail ToTrail(TrailJson t)
    {
        TrailCodes.TryParseType(t.Type, out var type);
        TrailCodes.TryParseDifficulty(t.Difficulty, out var difficulty);
        return new Trail(
            Id: t.Id!.Trim(),
            Name: t.Name!.Trim(),
            Type: type,
            Zone: t.Zone ?? "",
            DistanceKm: t.DistanceKm!.Value,
            ElevationGainM: t.ElevationGainM,
            MaxElevationM: t.MaxElevationM!.Value,
            DurationH: t.DurationH!.Value,
            Difficulty: difficulty,
            Lat: t.Lat!.Value,
            Lon: t.Lon!.Value,
            Exposed: t.Exposed,
            Notes: t.Notes ?? "",
            Approximate: t.Approximate);
    }
}

/// <summary>
/// Una ruta tal como viene en trails.json, sin validar: textos en vez de enums y nullable en los campos
/// obligatorios, para poder decir "falta el campo lat" en vez de tomarlo como 0.
/// </summary>
public sealed record TrailJson(
    string? Id,
    string? Name,
    string? Type,
    string? Zone,
    double? DistanceKm,
    int ElevationGainM,
    int? MaxElevationM,
    double? DurationH,
    string? Difficulty,
    double? Lat,
    double? Lon,
    bool Exposed,
    string? Notes,
    bool Approximate);

/// <summary>Un problema en una ruta del catálogo.</summary>
/// <param name="Index">Posición en la lista (base 0; en el mensaje se muestra como #1, #2...).</param>
/// <param name="TrailId">Id de la ruta, si lo tiene (ayuda a encontrarla en el archivo).</param>
/// <param name="Field">Nombre del campo como está en el JSON (<c>lat</c>, <c>distanceKm</c>...).</param>
/// <param name="Problem">Qué está mal, con el valor recibido.</param>
public sealed record TrailCatalogError(int Index, string? TrailId, string Field, string Problem)
{
    public override string ToString() =>
        $"ruta #{Index + 1} ({(string.IsNullOrWhiteSpace(TrailId) ? "sin id" : $"id '{TrailId}'")}), campo '{Field}': {Problem}";
}

/// <summary>
/// trails.json no se pudo cargar o tiene datos inválidos. Program.cs la captura al iniciar, la loguea a stderr
/// y termina con código 1 (fail fast): mejor no arrancar que servir rutas con coordenadas o distancias rotas.
/// </summary>
public sealed class TrailCatalogException(string message, IReadOnlyList<TrailCatalogError> errors) : Exception(message)
{
    /// <summary>Errores por ruta y campo (vacía si el problema es el archivo en sí: no existe, JSON inválido, vacío).</summary>
    public IReadOnlyList<TrailCatalogError> Errors { get; } = errors;
}
