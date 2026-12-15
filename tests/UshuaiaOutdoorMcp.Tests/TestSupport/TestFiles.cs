namespace UshuaiaOutdoorMcp.Tests.TestSupport;

/// <summary>Archivos de prueba de la carpeta Fixtures/ (se copian al output del proyecto de tests).</summary>
public static class TestFiles
{
    /// <summary>Respuesta real de Open-Meteo para Laguna Esmeralda (450 m) el 2026-12-15, guardada tal cual.</summary>
    public const string OpenMeteoLagunaEsmeralda = "open-meteo-laguna-esmeralda-2026-12-15.json";

    /// <summary>Catálogo propio de 3 rutas: los tests nunca leen el Data/trails.json real.</summary>
    public const string Trails = "trails.test.json";

    public static string PathOf(string name) => Path.Combine(AppContext.BaseDirectory, "Fixtures", name);

    public static string Read(string name) => File.ReadAllText(PathOf(name));
}
