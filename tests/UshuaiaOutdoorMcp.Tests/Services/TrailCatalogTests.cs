using System.Text.Json.Nodes;
using UshuaiaOutdoor.Models;
using UshuaiaOutdoor.Services;
using UshuaiaOutdoorMcp.Tests.TestSupport;

namespace UshuaiaOutdoorMcp.Tests.Services;

/// <summary>
/// Validación de trails.json al cargar: cada regla, con el mensaje exacto (ruta, campo y valor), y que se junten
/// todos los errores. Los catálogos se arman en memoria a partir de una ruta válida a la que se le rompe un campo.
/// </summary>
public class TrailCatalogTests
{
    private const string Source = "trails.json";

    /// <summary>Una ruta válida con todos los campos, como objeto JSON editable.</summary>
    private static JsonObject ValidTrail(string id = "valle") => new()
    {
        ["id"] = id,
        ["name"] = $"Ruta {id}",
        ["type"] = "trekking",
        ["zone"] = "Zona de prueba",
        ["distanceKm"] = 8,
        ["elevationGainM"] = 300,
        ["maxElevationM"] = 500,
        ["durationH"] = 3.5,
        ["difficulty"] = "Media",
        ["lat"] = -54.8,
        ["lon"] = -68.3,
        ["exposed"] = false,
        ["notes"] = "",
        ["approximate"] = true,
    };

    private static JsonObject ValidTrailWith(string field, JsonNode? value)
    {
        var trail = ValidTrail();
        trail[field] = value;
        return trail;
    }

    private static JsonObject ValidTrailWithout(string field)
    {
        var trail = ValidTrail();
        trail.Remove(field);
        return trail;
    }

    private static IReadOnlyList<Trail> Parse(params JsonObject[] trails) =>
        TrailCatalog.Parse(new JsonArray(trails).ToJsonString(), Source);

    private static TrailCatalogError SingleError(params JsonObject[] trails) =>
        Should.Throw<TrailCatalogException>(() => Parse(trails)).Errors.ShouldHaveSingleItem();

    // ---------- Catálogo válido ----------

    [Fact]
    public void A_valid_catalog_is_parsed_into_trails_with_enums()
    {
        var trail = Parse(ValidTrail(), ValidTrail("cumbre")).First();

        trail.Id.ShouldBe("valle");
        trail.Type.ShouldBe(TrailType.Trekking);
        trail.Difficulty.ShouldBe(TrailDifficulty.Media);
        trail.DurationH.ShouldBe(3.5);
        trail.Approximate.ShouldBeTrue();
    }

    [Fact]
    public void The_json_keeps_its_text_values_for_type_and_difficulty()
    {
        // Los enums no cambian el archivo: siguen siendo "montanismo" y "Media-Alta", sin distinguir mayúsculas.
        var trail = Parse(ValidTrailWith("type", "Montanismo")).Single();
        trail.Type.ShouldBe(TrailType.Montanismo);

        Parse(ValidTrailWith("difficulty", "media-alta")).Single().Difficulty.ShouldBe(TrailDifficulty.MediaAlta);
    }

    [Fact]
    public void Optional_fields_can_be_missing()
    {
        var trail = ValidTrail();
        foreach (var field in new[] { "zone", "notes", "elevationGainM", "exposed", "approximate" })
            trail.Remove(field);

        var parsed = Parse(trail).Single();

        parsed.Zone.ShouldBe("");
        parsed.Notes.ShouldBe("");
        parsed.ElevationGainM.ShouldBe(0);
    }

    [Theory]
    [InlineData("lat", -90)]
    [InlineData("lat", 90)]
    [InlineData("lon", -180)]
    [InlineData("lon", 180)]
    [InlineData("maxElevationM", 0)]
    public void Limits_are_inclusive(string field, double value)
    {
        JsonNode node = field == "maxElevationM" ? JsonValue.Create((int)value) : JsonValue.Create(value);

        Parse(ValidTrailWith(field, node)).ShouldHaveSingleItem();
    }

    [Fact]
    public void The_real_catalog_shape_is_valid()
    {
        // Mismo formato que Data/trails.json (fixture de 4 rutas): la validación no rompe el JSON existente.
        new TrailRepository(TestFiles.PathOf(TestFiles.Trails)).GetAll().Count.ShouldBe(4);
    }

    // ---------- Una regla por test, con el mensaje exacto ----------

    [Fact]
    public void A_duplicated_id_names_both_positions()
    {
        var error = SingleError(ValidTrail("valle"), ValidTrail("otro"), ValidTrail("valle"));

        error.ToString().ShouldBe("ruta #3 (id 'valle'), campo 'id': 'valle' está repetido (ya lo usa la ruta #1)");
    }

    [Fact]
    public void Ids_that_differ_only_in_case_are_duplicated()
    {
        // TrailRepository.Find ignora mayúsculas: "Valle" y "valle" serían la misma ruta.
        var error = SingleError(ValidTrail("valle"), ValidTrail("VALLE"));

        error.Field.ShouldBe("id");
        error.Index.ShouldBe(1);
    }

    [Theory]
    [InlineData("lat", -90.5, "-90.5 está fuera de rango (tiene que estar entre -90 y 90)")]
    [InlineData("lat", 91, "91 está fuera de rango (tiene que estar entre -90 y 90)")]
    [InlineData("lon", -180.1, "-180.1 está fuera de rango (tiene que estar entre -180 y 180)")]
    [InlineData("lon", 200, "200 está fuera de rango (tiene que estar entre -180 y 180)")]
    public void Coordinates_out_of_range_are_rejected(string field, double value, string problem)
    {
        using var _ = CultureScope.Argentina(); // el mensaje usa punto decimal, como el JSON

        var error = SingleError(ValidTrailWith(field, value));

        error.ToString().ShouldBe($"ruta #1 (id 'valle'), campo '{field}': {problem}");
    }

    [Fact]
    public void An_unknown_type_lists_the_valid_ones()
    {
        var error = SingleError(ValidTrailWith("type", "ciclismo"));

        error.ToString().ShouldBe(
            "ruta #1 (id 'valle'), campo 'type': 'ciclismo' no es un tipo válido (valores válidos: trekking, running, montanismo)");
    }

    [Fact]
    public void Type_with_enye_is_not_the_json_code()
    {
        // El código del JSON (y del filtro de listar_rutas) es sin eñe; "montañismo" es solo la etiqueta para mostrar.
        SingleError(ValidTrailWith("type", "montañismo")).Field.ShouldBe("type");
    }

    [Fact]
    public void An_unknown_difficulty_lists_the_valid_ones()
    {
        var error = SingleError(ValidTrailWith("difficulty", "Extrema"));

        error.ToString().ShouldBe(
            "ruta #1 (id 'valle'), campo 'difficulty': 'Extrema' no es una dificultad válida " +
            "(valores válidos: Baja, Baja-Media, Media, Media-Alta, Alta)");
    }

    [Theory]
    [InlineData("distanceKm", 0, "0 tiene que ser mayor que 0")]
    [InlineData("distanceKm", -3, "-3 tiene que ser mayor que 0")]
    [InlineData("durationH", 0, "0 tiene que ser mayor que 0")]
    [InlineData("durationH", -0.5, "-0.5 tiene que ser mayor que 0")]
    public void Distance_and_duration_must_be_positive(string field, double value, string problem)
    {
        var error = SingleError(ValidTrailWith(field, value));

        error.ToString().ShouldBe($"ruta #1 (id 'valle'), campo '{field}': {problem}");
    }

    [Fact]
    public void A_negative_max_elevation_is_rejected()
    {
        var error = SingleError(ValidTrailWith("maxElevationM", -1));

        error.ToString().ShouldBe(
            "ruta #1 (id 'valle'), campo 'maxElevationM': -1 no puede ser negativo (altura máxima en metros sobre el nivel del mar)");
    }

    [Theory]
    [InlineData("id", "falta o está vacío")]
    [InlineData("name", "falta o está vacío")]
    [InlineData("type", "falta (valores válidos: trekking, running, montanismo)")]
    [InlineData("difficulty", "falta (valores válidos: Baja, Baja-Media, Media, Media-Alta, Alta)")]
    [InlineData("lat", "falta")]
    [InlineData("lon", "falta")]
    [InlineData("distanceKm", "falta")]
    [InlineData("durationH", "falta")]
    [InlineData("maxElevationM", "falta")]
    public void A_missing_required_field_is_reported_instead_of_taken_as_zero(string field, string problem)
    {
        var error = SingleError(ValidTrailWithout(field));

        error.Field.ShouldBe(field);
        error.Problem.ShouldBe(problem);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void A_blank_id_is_reported_as_a_trail_without_id(string id)
    {
        var error = SingleError(ValidTrail(id));

        error.ToString().ShouldBe("ruta #1 (sin id), campo 'id': falta o está vacío");
    }

    [Fact]
    public void A_null_element_is_reported_with_its_position()
    {
        var json = $"[{ValidTrail().ToJsonString()}, null]";

        var error = Should.Throw<TrailCatalogException>(() => TrailCatalog.Parse(json, Source)).Errors.ShouldHaveSingleItem();

        error.ToString().ShouldStartWith("ruta #2 (sin id), campo '(ruta)': es null");
    }

    // ---------- Todos los errores juntos, y problemas del archivo ----------

    [Fact]
    public void Every_error_of_every_trail_is_reported_in_one_message()
    {
        var ex = Should.Throw<TrailCatalogException>(() => new TrailRepository(TestFiles.PathOf("trails.invalid.json")));

        ex.Errors.Select(e => e.ToString()).ShouldBe(
        [
            "ruta #1 (id 'valle-roto'), campo 'type': 'ciclismo' no es un tipo válido (valores válidos: trekking, running, montanismo)",
            "ruta #1 (id 'valle-roto'), campo 'lat': -95 está fuera de rango (tiene que estar entre -90 y 90)",
            "ruta #1 (id 'valle-roto'), campo 'distanceKm': 0 tiene que ser mayor que 0",
            "ruta #2 (id 'VALLE-ROTO'), campo 'id': 'VALLE-ROTO' está repetido (ya lo usa la ruta #1)",
            "ruta #2 (id 'VALLE-ROTO'), campo 'maxElevationM': -1 no puede ser negativo (altura máxima en metros sobre el nivel del mar)",
        ]);
        ex.Message.ShouldStartWith(
            $"El catálogo de rutas '{TestFiles.PathOf("trails.invalid.json")}' tiene 5 errores; el servidor no arranca hasta corregirlo:");
        ex.Message.ShouldEndWith(Environment.NewLine + "  - " + ex.Errors[^1]);
    }

    [Fact]
    public void A_single_error_is_singular_in_the_message()
    {
        var ex = Should.Throw<TrailCatalogException>(() => Parse(ValidTrailWith("durationH", 0)));

        ex.Message.ShouldBe(
            "El catálogo de rutas 'trails.json' tiene 1 error; el servidor no arranca hasta corregirlo:" + Environment.NewLine +
            "  - ruta #1 (id 'valle'), campo 'durationH': 0 tiene que ser mayor que 0");
    }

    [Theory]
    [InlineData("[]")]
    [InlineData("null")]
    public void An_empty_catalog_is_rejected(string json)
    {
        var ex = Should.Throw<TrailCatalogException>(() => TrailCatalog.Parse(json, Source));

        ex.Message.ShouldBe("El catálogo de rutas 'trails.json' está vacío: tiene que ser una lista JSON con al menos una ruta.");
        ex.Errors.ShouldBeEmpty();
    }

    [Fact]
    public void Broken_json_syntax_says_the_line()
    {
        var json = "[\n  { \"id\": \"valle\", }\n]"; // coma colgante

        var ex = Should.Throw<TrailCatalogException>(() => TrailCatalog.Parse(json, Source));

        ex.Message.ShouldStartWith("El catálogo de rutas 'trails.json' no es un JSON válido: línea 2, en $[0]");
        ex.Message.ShouldNotContain("LineNumber");
    }

    [Fact]
    public void A_text_where_a_number_goes_names_the_field()
    {
        var ex = Should.Throw<TrailCatalogException>(() => Parse(ValidTrailWith("distanceKm", "nueve")));

        ex.Message.ShouldBe(
            "El catálogo de rutas 'trails.json' no es un JSON válido: línea 1, en $[0].distanceKm: " +
            "el valor no tiene el tipo esperado (por ejemplo, texto donde va un número)");
    }

    [Fact]
    public void A_missing_file_is_a_clear_catalog_error()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "no-existe", "trails.json");

        var ex = Should.Throw<TrailCatalogException>(() => new TrailRepository(path));

        ex.Message.ShouldBe($"No encontré el catálogo de rutas en '{path}'.");
    }
}
