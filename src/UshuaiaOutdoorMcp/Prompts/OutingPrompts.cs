using System.ComponentModel;
using ModelContextProtocol.Server;
using UshuaiaOutdoor.Services;

namespace UshuaiaOutdoor.Prompts;

/// <summary>
/// Prompts: plantillas que el USUARIO elige desde el cliente (en Claude Desktop, el botón "+").
/// A diferencia de las tools (las decide el modelo), acá el servidor arma el mensaje inicial
/// y el modelo lo recibe como si el usuario lo hubiera escrito.
/// </summary>
[McpServerPromptType]
public static class OutingPrompts
{
    [McpServerPrompt(Name = "planificar_salida")]
    [Description("Arma un plan completo para una salida: semáforo del clima, mejor horario, equipo y seguridad.")]
    public static string PlanOuting(
        TrailRepository repo,
        [Description("Id de la ruta o parte de su nombre (ej. 'laguna-esmeralda').")] string ruta,
        [Description("Fecha yyyy-MM-dd. Vacío = hoy.")] string? fecha = null)
    {
        // Los argumentos de un prompt vienen del cliente sin validar: si la ruta no existe,
        // le pedimos al modelo que la busque en vez de inventar datos.
        var t = repo.Find(ruta);
        var cuando = string.IsNullOrWhiteSpace(fecha) ? "hoy" : $"el {fecha.Trim()}";
        var queRuta = t is null
            ? $"la ruta \"{ruta}\" (no está con ese nombre: usá listar_rutas para encontrar la más parecida y confirmá conmigo antes de seguir)"
            : $"{t.Name} [{t.Id}]";

        return $"""
            Quiero hacer {queRuta} {cuando}. Armame un plan de salida:

            1. Usá detalle_ruta para conocer la ruta y evaluar_salida para el semáforo y la mejor ventana horaria.
            2. Si el semáforo no es VERDE, mirá pronostico_ruta de los próximos días y proponé una fecha mejor.
            3. Con eso, dame:
               - Veredicto en una línea (VERDE / AMARILLO / ROJO) y por qué.
               - Horario: hora de salida del auto, inicio de la caminata y hora límite para emprender la vuelta.
               - Equipo según el pronóstico (capas, calzado, crampones/polainas si hay nieve o barro, agua, comida).
               - Riesgos concretos de esta ruta con este clima.
               - Recordatorio de avisar el itinerario a alguien.

            Sé concreto y breve. Si algún dato de la ruta figura como aproximado, aclaralo.
            """;
    }
}
