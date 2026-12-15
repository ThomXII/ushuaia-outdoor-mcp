using UshuaiaOutdoor.Prompts;
using UshuaiaOutdoorMcp.Tests.TestSupport;

namespace UshuaiaOutdoorMcp.Tests.Prompts;

/// <summary>Prompt <c>planificar_salida</c>: el mensaje inicial que el usuario elige desde el cliente.</summary>
public class OutingPromptsTests
{
    private readonly ToolTestContext _ctx = new();

    [Fact]
    public void Names_the_trail_with_its_id_and_the_requested_date()
    {
        var prompt = OutingPrompts.PlanOuting(_ctx.Trails, "esmeralda", " 2026-12-20 ");

        prompt.ShouldStartWith("Quiero hacer Laguna Esmeralda [laguna-esmeralda] el 2026-12-20. Armame un plan de salida:");
        prompt.ShouldContain("evaluar_salida");
    }

    [Fact]
    public void Without_a_date_plans_for_today()
    {
        OutingPrompts.PlanOuting(_ctx.Trails, "costanera").ShouldStartWith("Quiero hacer Costanera de Ushuaia [costanera] hoy.");
    }

    [Fact]
    public void An_unknown_trail_asks_the_model_to_search_it_instead_of_inventing_data()
    {
        var prompt = OutingPrompts.PlanOuting(_ctx.Trails, "aconcagua");

        prompt.ShouldContain("la ruta \"aconcagua\" (no está con ese nombre: usá listar_rutas");
    }
}
