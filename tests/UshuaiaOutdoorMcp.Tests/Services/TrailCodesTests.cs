using UshuaiaOutdoor.Models;

namespace UshuaiaOutdoorMcp.Tests.Services;

/// <summary>Traducción entre los enums de tipo/dificultad y los textos de trails.json.</summary>
public class TrailCodesTests
{
    [Theory]
    [InlineData(TrailType.Trekking, "trekking", "trekking")]
    [InlineData(TrailType.Running, "running", "running")]
    [InlineData(TrailType.Montanismo, "montanismo", "montañismo")]
    public void Each_type_has_a_json_code_and_a_display_label(TrailType type, string code, string label)
    {
        type.ToCode().ShouldBe(code);
        type.ToLabel().ShouldBe(label);
        TrailCodes.TryParseType(code, out var parsed).ShouldBeTrue();
        parsed.ShouldBe(type);
    }

    [Theory]
    [InlineData(TrailDifficulty.Baja, "Baja")]
    [InlineData(TrailDifficulty.BajaMedia, "Baja-Media")]
    [InlineData(TrailDifficulty.Media, "Media")]
    [InlineData(TrailDifficulty.MediaAlta, "Media-Alta")]
    [InlineData(TrailDifficulty.Alta, "Alta")]
    public void Each_difficulty_round_trips_through_its_json_label(TrailDifficulty difficulty, string label)
    {
        difficulty.ToLabel().ShouldBe(label);
        TrailCodes.TryParseDifficulty(label, out var parsed).ShouldBeTrue();
        parsed.ShouldBe(difficulty);
    }

    [Fact]
    public void Every_enum_value_has_a_text()
    {
        // Si se agrega un valor al enum sin su texto, ToCode/ToLabel explotarían en runtime: mejor acá.
        TrailCodes.TypeCodes.Count.ShouldBe(Enum.GetValues<TrailType>().Length);
        TrailCodes.DifficultyLabels.Count.ShouldBe(Enum.GetValues<TrailDifficulty>().Length);
    }

    [Theory]
    [InlineData(" RUNNING ", TrailType.Running)]
    [InlineData("Montanismo", TrailType.Montanismo)]
    public void Type_parsing_ignores_case_and_surrounding_spaces(string code, TrailType expected)
    {
        TrailCodes.TryParseType(code, out var parsed).ShouldBeTrue();
        parsed.ShouldBe(expected);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("ciclismo")]
    [InlineData("montañismo")]
    public void Unknown_types_do_not_parse(string? code)
    {
        TrailCodes.TryParseType(code, out _).ShouldBeFalse();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("Extrema")]
    [InlineData("BajaMedia")] // nombre del enum, no la etiqueta del JSON
    public void Unknown_difficulties_do_not_parse(string? label)
    {
        TrailCodes.TryParseDifficulty(label, out _).ShouldBeFalse();
    }
}
