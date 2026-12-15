using System.ComponentModel;
using System.Globalization;
using System.Text;
using Microsoft.Extensions.DependencyInjection;
using ModelContextProtocol;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;
using UshuaiaOutdoor.Models;
using UshuaiaOutdoor.Services;

namespace UshuaiaOutdoor.Resources;

/// <summary>
/// Resources: DATOS que la aplicación (el cliente o el usuario) elige adjuntar al contexto, identificados por una URI.
/// A diferencia de una tool, leer un resource no lo decide el modelo ni ejecuta lógica con argumentos: es "abrir un
/// documento". Acá cada ruta es una ficha en Markdown (<c>trail://laguna-esmeralda</c>) y el catálogo completo es
/// <c>trail://catalog</c>.
/// </summary>
/// <remarks>
/// <para>
/// <b>Cómo los arma el SDK:</b> un <c>[McpServerResource]</c> cuya UriTemplate NO tiene parámetros es un resource
/// "directo" (sale en <c>resources/list</c>); si tiene parámetros (<c>{id}</c>) es un <i>resource template</i> (sale en
/// <c>resources/templates/list</c>) y el SDK le pasa el pedazo de la URI como argumento del método.
/// </para>
/// <para>
/// Un template solo dice "existe trail://{id}", no qué ids hay. Para que el cliente pueda mostrar cada ficha en
/// <c>resources/list</c>, <see cref="ListTrails"/> se registra como handler de list: el SDK le suma los resources
/// directos (el catálogo) y para leer primero busca una URI exacta (<c>trail://catalog</c>) y después prueba los
/// templates (<c>trail://{id}</c>). Por eso "catalog" no choca con el template.
/// </para>
/// </remarks>
[McpServerResourceType]
public static class TrailResources
{
    public const string CatalogUri = "trail://catalog";
    public const string TrailUriTemplate = "trail://{id}";
    public const string MimeType = "text/markdown";

    public static string UriOf(Trail trail) => $"trail://{trail.Id}";

    [McpServerResource(UriTemplate = CatalogUri, Name = "catalogo_rutas", Title = "Catálogo de rutas de Ushuaia", MimeType = MimeType)]
    [Description("Tabla en Markdown con todas las rutas (tipo, distancia, desnivel, duración, dificultad, viento) y el link a la ficha de cada una.")]
    public static string Catalog(TrailRepository repo) => CatalogMarkdown(repo.GetAll());

    [McpServerResource(UriTemplate = TrailUriTemplate, Name = "ficha_ruta", Title = "Ficha de ruta", MimeType = MimeType)]
    [Description("Ficha en Markdown de una ruta: datos, notas y advertencia si los datos son aproximados. El id es el de listar_rutas (ej. trail://laguna-esmeralda).")]
    public static string TrailSheet(TrailRepository repo, string id)
    {
        // Solo id exacto: una URI identifica una ruta; la búsqueda por nombre queda para las tools.
        // ResourceNotFound (-32002) es el código que define la spec de MCP para una URI que no existe.
        var trail = repo.FindById(Uri.UnescapeDataString(id))
            ?? throw new McpProtocolException(
                $"No existe la ruta '{id}'. Leé {CatalogUri} (o usá listar_rutas) para ver los ids disponibles.",
                McpErrorCode.ResourceNotFound);
        return SheetMarkdown(trail);
    }

    /// <summary>Handler de <c>resources/list</c>: una entrada concreta por ruta (el SDK le agrega <c>trail://catalog</c>).</summary>
    public static ValueTask<ListResourcesResult> ListTrails(RequestContext<ListResourcesRequestParams> context, CancellationToken cancellationToken)
    {
        var repo = context.Services?.GetRequiredService<TrailRepository>()
            ?? throw new InvalidOperationException("El request no tiene IServiceProvider para resolver TrailRepository.");
        return ValueTask.FromResult(new ListResourcesResult { Resources = repo.GetAll().Select(ToResource).ToList() });
    }

    public static Resource ToResource(Trail t) => new()
    {
        Uri = UriOf(t),
        Name = t.Id,
        Title = t.Name,
        MimeType = MimeType,
        Description = $"Ficha de {t.Name}: {t.Type.ToLabel()}, {Num(t.DistanceKm)} km, +{t.ElevationGainM} m, " +
                      $"dificultad {t.Difficulty.ToLabel()}" + (t.Approximate ? " (datos aproximados)." : "."),
    };

    // ---------- Markdown ----------

    // Números como se leen en Argentina ("3,5 h"), siempre igual sin importar la cultura de la PC o del CI.
    // Las coordenadas van con punto: con coma decimal "-54,8, -68,3" sería ambiguo.
    private static readonly CultureInfo Es = CultureInfo.GetCultureInfo("es-AR");
    private static string Num(double value) => value.ToString("0.##", Es);
    private static string Coord(double value) => value.ToString("0.0#####", CultureInfo.InvariantCulture);

    /// <summary>En una celda de tabla Markdown, "|" corta la columna.</summary>
    private static string Cell(string text) => text.Replace("|", "\\|").ReplaceLineEndings(" ");

    public static string SheetMarkdown(Trail t)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"# {t.Name}").AppendLine();
        if (t.Approximate)
            sb.AppendLine("> ⚠️ **Datos aproximados**: distancia, desnivel, alturas y coordenadas están pendientes de verificar. " +
                          "Usalos como referencia, no para navegar.").AppendLine();

        sb.AppendLine("| Dato | Valor |")
          .AppendLine("|---|---|")
          .AppendLine($"| Id | `{t.Id}` |")
          .AppendLine($"| Tipo | {t.Type.ToLabel()} |")
          .AppendLine($"| Zona | {Cell(t.Zone)} |")
          .AppendLine($"| Distancia | {Num(t.DistanceKm)} km |")
          .AppendLine($"| Desnivel positivo | +{t.ElevationGainM} m |")
          .AppendLine($"| Altura máxima | {t.MaxElevationM} m |")
          .AppendLine($"| Duración estimada | ~{Num(t.DurationH)} h |")
          .AppendLine($"| Dificultad | {t.Difficulty.ToLabel()} |")
          .AppendLine($"| Expuesta al viento | {(t.Exposed ? "sí (cumbre, filo o glaciar: umbrales de ráfagas más bajos)" : "no")} |")
          .AppendLine($"| Coordenadas | {Coord(t.Lat)}, {Coord(t.Lon)} |")
          .AppendLine();

        if (!string.IsNullOrWhiteSpace(t.Notes))
            sb.AppendLine("## Notas").AppendLine().AppendLine(t.Notes.Trim()).AppendLine();

        sb.AppendLine("## Para planificar").AppendLine()
          .AppendLine($"- Semáforo y mejor horario: tool `evaluar_salida` con ruta `{t.Id}`.")
          .AppendLine($"- Pronóstico de varios días a {t.MaxElevationM} m: tool `pronostico_ruta`.")
          .AppendLine("- Plan completo (horarios, equipo, riesgos): prompt `planificar_salida`.");
        return sb.ToString();
    }

    public static string CatalogMarkdown(IReadOnlyList<Trail> trails)
    {
        var approximate = trails.Count(t => t.Approximate);
        var sb = new StringBuilder();
        sb.AppendLine("# Catálogo de rutas de Ushuaia").AppendLine();
        sb.Append($"{trails.Count} {(trails.Count == 1 ? "ruta" : "rutas")}. Cada ficha está en `trail://<id>`.");
        if (approximate > 0)
            sb.Append($" ⚠️ {approximate} con datos aproximados (pendientes de verificar).");
        sb.AppendLine().AppendLine();

        sb.AppendLine("| Ruta | Tipo | Zona | Distancia | Desnivel | Duración | Dificultad | Viento |")
          .AppendLine("|---|---|---|---|---|---|---|---|");
        foreach (var t in trails)
            sb.AppendLine($"| [{Cell(t.Name)}]({UriOf(t)}){(t.Approximate ? " ⚠️" : "")} | {t.Type.ToLabel()} | {Cell(t.Zone)} | " +
                          $"{Num(t.DistanceKm)} km | +{t.ElevationGainM} m | ~{Num(t.DurationH)} h | {t.Difficulty.ToLabel()} | " +
                          $"{(t.Exposed ? "expuesta" : "reparada")} |");
        return sb.ToString();
    }
}
