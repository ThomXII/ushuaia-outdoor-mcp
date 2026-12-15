using ModelContextProtocol;
using UshuaiaOutdoor.Resources;
using UshuaiaOutdoorMcp.Tests.TestSupport;

namespace UshuaiaOutdoorMcp.Tests.Resources;

/// <summary>
/// Contenido de los resources (fichas en Markdown), llamando a los métodos directo.
/// Lo que ve un cliente por el protocolo (list, templates, read) está en <see cref="ResourcesProtocolTests"/>.
/// </summary>
public class TrailResourcesTests
{
    private readonly ToolTestContext _ctx = new();

    [Fact]
    public void A_trail_sheet_is_markdown_with_every_field_and_the_planning_hints()
    {
        var sheet = TrailResources.TrailSheet(_ctx.Trails, "cerro-guanaco");

        sheet.ShouldStartWith("# Cerro Guanaco\n".ReplaceLineEndings());
        sheet.ShouldContain("| Id | `cerro-guanaco` |");
        sheet.ShouldContain("| Tipo | montañismo |");
        sheet.ShouldContain("| Zona | Parque Nacional Tierra del Fuego |");
        sheet.ShouldContain("| Distancia | 8 km |");
        sheet.ShouldContain("| Desnivel positivo | +950 m |");
        sheet.ShouldContain("| Altura máxima | 970 m |");
        sheet.ShouldContain("| Duración estimada | ~6 h |");
        sheet.ShouldContain("| Dificultad | Alta |");
        sheet.ShouldContain("| Expuesta al viento | sí");
        sheet.ShouldContain("| Coordenadas | -54.84, -68.52 |");
        sheet.ShouldContain("## Notas" + Environment.NewLine + Environment.NewLine + "Ruta de prueba expuesta al viento.");
        sheet.ShouldContain("tool `evaluar_salida` con ruta `cerro-guanaco`");
        sheet.ShouldContain("prompt `planificar_salida`");
    }

    [Fact]
    public void A_sheet_with_approximate_data_starts_with_a_warning()
    {
        var sheet = TrailResources.TrailSheet(_ctx.Trails, "laguna-esmeralda");

        sheet.ShouldContain("> ⚠️ **Datos aproximados**");
    }

    [Fact]
    public void A_sheet_with_verified_data_has_no_warning()
    {
        TrailResources.TrailSheet(_ctx.Trails, "cerro-guanaco").ShouldNotContain("aproximados");
    }

    [Theory]
    [InlineData("es-AR")]
    [InlineData("en-US")]
    [InlineData("")] // invariante
    public void Decimals_use_comma_and_coordinates_use_a_point_whatever_the_machine_culture(string culture)
    {
        // La cultura del proceso no importa: la ficha siempre usa es-AR para cantidades y punto para coordenadas.
        using var _ = new CultureScope(culture);
        var trail = _ctx.Trails.FindById("mirador-costanera")!;

        var sheet = TrailResources.SheetMarkdown(trail);

        sheet.ShouldContain("| Duración estimada | ~0,5 h |");
        sheet.ShouldContain("| Coordenadas | -54.8, -68.3 |");
    }

    [Fact]
    public void A_sheet_without_notes_has_no_notes_section()
    {
        var trail = TestTrails.Sheltered; // Notes = ""

        TrailResources.SheetMarkdown(trail).ShouldNotContain("## Notas");
    }

    [Fact]
    public void A_pipe_in_the_zone_does_not_break_the_markdown_table()
    {
        var trail = TestTrails.Sheltered with { Zone = "Ruta 3 | km 3040" };

        TrailResources.SheetMarkdown(trail).ShouldContain("| Zona | Ruta 3 \\| km 3040 |");
    }

    [Theory]
    [InlineData("COSTANERA")]
    [InlineData("costanera")]
    public void A_sheet_is_found_by_exact_id_ignoring_case(string id)
    {
        TrailResources.TrailSheet(_ctx.Trails, id).ShouldStartWith("# Costanera de Ushuaia");
    }

    [Theory]
    [InlineData("aconcagua")]
    [InlineData("Esmeralda")] // parte del nombre: vale en las tools, no en una URI
    public void An_unknown_id_is_a_resource_not_found_error_that_points_to_the_catalog(string id)
    {
        var ex = Should.Throw<McpProtocolException>(() => TrailResources.TrailSheet(_ctx.Trails, id));

        ex.ErrorCode.ShouldBe(McpErrorCode.ResourceNotFound);
        ex.Message.ShouldBe($"No existe la ruta '{id}'. Leé trail://catalog (o usá listar_rutas) para ver los ids disponibles.");
    }

    [Fact]
    public void The_catalog_has_one_linked_row_per_trail_and_counts_the_approximate_ones()
    {
        var catalog = TrailResources.Catalog(_ctx.Trails);

        catalog.ShouldStartWith("# Catálogo de rutas de Ushuaia");
        catalog.ShouldContain("4 rutas. Cada ficha está en `trail://<id>`. ⚠️ 1 con datos aproximados (pendientes de verificar).");
        catalog.ShouldContain("| [Laguna Esmeralda](trail://laguna-esmeralda) ⚠️ | trekking | Valle de Lobos | 9 km | +250 m | ~4 h | Baja-Media | reparada |");
        catalog.ShouldContain("| [Cerro Guanaco](trail://cerro-guanaco) | montañismo |");
        catalog.ShouldContain("| [Mirador de la Costanera](trail://mirador-costanera) | running |");
        catalog.ShouldContain("| [Costanera de Ushuaia](trail://costanera) | running |");
    }

    [Fact]
    public void A_catalog_without_approximate_trails_has_no_warning()
    {
        var catalog = TrailResources.CatalogMarkdown([TestTrails.Sheltered]);

        catalog.ShouldContain("1 ruta. Cada ficha está en `trail://<id>`.");
        catalog.ShouldNotContain("⚠️");
    }

    [Fact]
    public void Each_trail_becomes_a_listed_resource_with_its_own_uri()
    {
        var resource = TrailResources.ToResource(_ctx.Trails.FindById("laguna-esmeralda")!);

        resource.Uri.ShouldBe("trail://laguna-esmeralda");
        resource.Name.ShouldBe("laguna-esmeralda");
        resource.Title.ShouldBe("Laguna Esmeralda");
        resource.MimeType.ShouldBe("text/markdown");
        resource.Description.ShouldBe("Ficha de Laguna Esmeralda: trekking, 9 km, +250 m, dificultad Baja-Media (datos aproximados).");
    }
}
