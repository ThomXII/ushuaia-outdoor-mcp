using ModelContextProtocol;
using UshuaiaOutdoor.Tools;
using UshuaiaOutdoorMcp.Tests.TestSupport;

namespace UshuaiaOutdoorMcp.Tests.Tools;

/// <summary>Tools del catálogo (<c>listar_rutas</c>, <c>detalle_ruta</c>): no dependen del clima ni de la red.</summary>
public class TrailToolsTests
{
    private readonly ToolTestContext _ctx = new();

    private static string[] Lines(string text) => text.ReplaceLineEndings("\n").TrimEnd('\n').Split('\n');

    [Fact]
    public void Listing_without_a_filter_shows_one_line_per_trail_and_flags_exposed_ones()
    {
        using var _ = CultureScope.Argentina();

        var lines = Lines(TrailTools.ListTrails(_ctx.Trails));

        lines.Length.ShouldBe(4);
        lines[0].ShouldBe("- [laguna-esmeralda] Laguna Esmeralda (trekking) · Valle de Lobos · 9 km · +250 m · ~4 h · dificultad Baja-Media");
        lines[1].ShouldEndWith("dificultad Alta · expuesta al viento");
        lines[2].ShouldContain("~0,5 h");
    }

    [Fact]
    public void Listing_with_a_type_shows_only_that_type()
    {
        var lines = Lines(TrailTools.ListTrails(_ctx.Trails, "running"));

        lines.Length.ShouldBe(2);
        lines.ShouldAllBe(l => l.Contains("(running)"));
    }

    [Fact]
    public void Listing_an_unknown_type_explains_which_types_exist()
    {
        var output = TrailTools.ListTrails(_ctx.Trails, "ciclismo");

        output.ShouldBe(
            "No hay rutas del tipo 'ciclismo'. Tipos disponibles: montanismo, running, trekking. " +
            "Dejá el filtro vacío para ver todas.");
    }

    [Fact]
    public void Trail_detail_shows_the_full_card_with_the_approximate_data_notice()
    {
        using var _ = CultureScope.Argentina();

        var output = TrailTools.GetTrail(_ctx.Trails, "laguna-esmeralda");

        output.ShouldContain("Laguna Esmeralda [laguna-esmeralda]");
        output.ShouldContain("Distancia: 9 km · Desnivel: +250 m · Altura máx.: 450 m");
        output.ShouldContain("Expuesta al viento: no");
        output.ShouldContain("⚠ Datos aproximados, pendientes de verificar.");
    }

    [Fact]
    public void Trail_detail_of_verified_data_has_no_approximate_notice()
    {
        var output = TrailTools.GetTrail(_ctx.Trails, "cerro-guanaco");

        output.ShouldContain("Expuesta al viento: sí");
        output.ShouldNotContain("Datos aproximados");
    }

    [Fact]
    public void Trail_detail_of_an_unknown_trail_points_to_listar_rutas()
    {
        var ex = Should.Throw<McpException>(() => TrailTools.GetTrail(_ctx.Trails, "aconcagua"));

        ex.Message.ShouldBe("No encontré la ruta 'aconcagua'. Usá listar_rutas para ver los ids disponibles.");
    }
}
