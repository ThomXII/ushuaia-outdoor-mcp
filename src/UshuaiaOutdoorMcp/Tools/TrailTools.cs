using System.ComponentModel;
using System.Text;
using ModelContextProtocol.Server;
using UshuaiaOutdoor.Models;
using UshuaiaOutdoor.Services;

namespace UshuaiaOutdoor.Tools;

/// <summary>
/// Tools del catálogo de rutas.
/// Los parámetros que son servicios registrados en DI (TrailRepository, etc.) los inyecta el SDK;
/// el resto (con [Description]) son los argumentos que completa el modelo.
/// </summary>
[McpServerToolType]
public static class TrailTools
{
    [McpServerTool(Name = "listar_rutas", ReadOnly = true)]
    [Description("Lista las rutas de trekking, running y montañismo de Ushuaia y alrededores, " +
                 "con distancia, desnivel, duración y dificultad.")]
    public static string ListTrails(
        TrailRepository repo,
        [Description("Filtro opcional por tipo: 'trekking', 'running' o 'montanismo'. Vacío = todas.")]
        string? tipo = null)
    {
        var trails = repo.GetAll(tipo);
        if (trails.Count == 0)
        {
            var tipos = string.Join(", ", repo.GetAll().Select(t => t.Type.ToCode()).Distinct().Order());
            return $"No hay rutas del tipo '{tipo}'. Tipos disponibles: {tipos}. Dejá el filtro vacío para ver todas.";
        }

        var sb = new StringBuilder();
        foreach (var t in trails)
            sb.AppendLine($"- [{t.Id}] {t.Name} ({t.Type.ToCode()}) · {t.Zone} · {t.DistanceKm} km · " +
                          $"+{t.ElevationGainM} m · ~{t.DurationH} h · dificultad {t.Difficulty.ToLabel()}" +
                          (t.Exposed ? " · expuesta al viento" : ""));
        return sb.ToString();
    }

    [McpServerTool(Name = "detalle_ruta", ReadOnly = true)]
    [Description("Devuelve el detalle completo de una ruta: ubicación, altura máxima, notas y recomendaciones.")]
    public static string GetTrail(
        TrailRepository repo,
        [Description("Id de la ruta (ej. 'laguna-esmeralda') o parte de su nombre.")] string ruta)
    {
        var t = ToolInput.RequireTrail(repo, ruta);

        return $"""
            {t.Name} [{t.Id}]
            Tipo: {t.Type.ToCode()} · Zona: {t.Zone}
            Distancia: {t.DistanceKm} km · Desnivel: +{t.ElevationGainM} m · Altura máx.: {t.MaxElevationM} m
            Duración estimada: {t.DurationH} h · Dificultad: {t.Difficulty.ToLabel()}
            Expuesta al viento: {(t.Exposed ? "sí" : "no")}
            Coordenadas: {t.Lat}, {t.Lon}
            Notas: {t.Notes}
            {(t.Approximate ? "⚠ Datos aproximados, pendientes de verificar." : "")}
            """;
    }
}
