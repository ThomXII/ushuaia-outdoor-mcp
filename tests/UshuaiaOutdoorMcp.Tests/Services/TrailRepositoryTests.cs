using UshuaiaOutdoor.Models;
using UshuaiaOutdoor.Services;
using UshuaiaOutdoorMcp.Tests.TestSupport;

namespace UshuaiaOutdoorMcp.Tests.Services;

/// <summary>
/// Catálogo de rutas. Carga Fixtures/trails.test.json (4 rutas propias), no el Data/trails.json real:
/// así los tests no se rompen cuando Thomas corrige o agrega rutas reales.
/// </summary>
public class TrailRepositoryTests
{
    private readonly TrailRepository _repo = new(TestFiles.PathOf(TestFiles.Trails));

    [Fact]
    public void Loads_every_trail_from_the_given_file()
    {
        _repo.GetAll().Select(t => t.Id).ShouldBe(["laguna-esmeralda", "cerro-guanaco", "mirador-costanera", "costanera"]);
    }

    [Fact]
    public void Reads_every_field_of_a_trail_from_camel_case_json()
    {
        var trail = _repo.Find("cerro-guanaco")!;

        trail.Name.ShouldBe("Cerro Guanaco");
        trail.Type.ShouldBe(TrailType.Montanismo);
        trail.Difficulty.ShouldBe(TrailDifficulty.Alta);
        trail.MaxElevationM.ShouldBe(970);
        trail.DurationH.ShouldBe(6);
        trail.Lat.ShouldBe(-54.84);
        trail.Exposed.ShouldBeTrue();
        trail.Approximate.ShouldBeFalse();
    }

    [Theory]
    [InlineData("trekking", new[] { "laguna-esmeralda" })]
    [InlineData("RUNNING", new[] { "mirador-costanera", "costanera" })]
    [InlineData("  Montanismo  ", new[] { "cerro-guanaco" })]
    public void Filters_by_type_ignoring_case_and_surrounding_spaces(string type, string[] expectedIds)
    {
        _repo.GetAll(type).Select(t => t.Id).ShouldBe(expectedIds);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void An_empty_type_filter_returns_every_trail(string? type)
    {
        _repo.GetAll(type).Count.ShouldBe(4);
    }

    [Fact]
    public void An_unknown_type_returns_no_trails()
    {
        _repo.GetAll("ciclismo").ShouldBeEmpty();
    }

    [Theory]
    [InlineData("costanera")]
    [InlineData("COSTANERA")]
    [InlineData(" costanera ")]
    public void Finds_a_trail_by_exact_id_ignoring_case_and_spaces(string id)
    {
        _repo.Find(id)!.Id.ShouldBe("costanera");
    }

    [Theory]
    [InlineData("Esmeralda", "laguna-esmeralda")]
    [InlineData("guanaco", "cerro-guanaco")]
    [InlineData("de ushuaia", "costanera")]
    [InlineData("MIRADOR", "mirador-costanera")]
    public void Finds_a_trail_by_part_of_its_name_ignoring_case(string query, string expectedId)
    {
        _repo.Find(query)!.Id.ShouldBe(expectedId);
    }

    [Fact]
    public void An_exact_id_wins_over_an_earlier_trail_whose_name_contains_the_text()
    {
        // "Mirador de la Costanera" está antes en el archivo y su nombre contiene "costanera",
        // pero "costanera" es exactamente el id de otra ruta: gana el id.
        _repo.Find("costanera")!.Id.ShouldBe("costanera");
    }

    [Fact]
    public void When_several_names_match_returns_the_first_one_in_the_file()
    {
        // "costa" no es un id; lo contienen "Mirador de la Costanera" y "Costanera de Ushuaia", en ese orden.
        _repo.Find("costa")!.Id.ShouldBe("mirador-costanera");
    }

    [Fact]
    public void Returns_null_when_no_trail_matches()
    {
        _repo.Find("aconcagua").ShouldBeNull();
    }

    [Fact]
    public void The_default_constructor_reads_the_real_catalog_copied_next_to_the_executable()
    {
        // Único test que toca Data/trails.json: solo verifica que se copie al output y se pueda leer.
        new TrailRepository().GetAll().ShouldNotBeEmpty();
    }
}
