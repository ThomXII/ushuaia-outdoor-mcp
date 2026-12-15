using UshuaiaOutdoor.Models;

namespace UshuaiaOutdoor.Services;

/// <summary>
/// Catálogo de rutas, leído y validado una sola vez desde trails.json.
/// Si el archivo falta o tiene datos inválidos, el constructor tira <see cref="TrailCatalogException"/>
/// (Program.cs lo construye al iniciar para que el servidor no arranque con un catálogo roto).
/// </summary>
public class TrailRepository
{
    private readonly IReadOnlyList<Trail> _trails;

    /// <summary>Catálogo real: Data/trails.json junto al ejecutable (el csproj lo copia al output).</summary>
    public TrailRepository() : this(DefaultPath) { }

    /// <summary>Catálogo desde otro archivo (los tests cargan uno propio; Program.cs acepta <c>Trails:Path</c>).</summary>
    public TrailRepository(string path)
    {
        string json;
        try
        {
            json = File.ReadAllText(path);
        }
        catch (Exception ex) when (ex is FileNotFoundException or DirectoryNotFoundException)
        {
            throw new TrailCatalogException($"No encontré el catálogo de rutas en '{path}'.", []);
        }
        _trails = TrailCatalog.Parse(json, path);
    }

    public static string DefaultPath => Path.Combine(AppContext.BaseDirectory, "Data", "trails.json");

    /// <summary>Todas las rutas, o las de un tipo (código "trekking"/"running"/"montanismo"; un tipo desconocido no devuelve nada).</summary>
    public IReadOnlyList<Trail> GetAll(string? type = null)
    {
        if (string.IsNullOrWhiteSpace(type)) return _trails;
        return TrailCodes.TryParseType(type, out var t) ? _trails.Where(x => x.Type == t).ToList() : [];
    }

    /// <summary>Busca por id exacto y, si no hay, por parte del nombre (ignorando mayúsculas). Para lo que escribe el modelo.</summary>
    public Trail? Find(string idOrName)
    {
        var q = idOrName.Trim();
        return FindById(q) ?? _trails.FirstOrDefault(t => t.Name.Contains(q, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>Solo por id exacto (ignorando mayúsculas). Para las URIs de resources: una URI identifica una sola ruta.</summary>
    public Trail? FindById(string id) =>
        _trails.FirstOrDefault(t => t.Id.Equals(id.Trim(), StringComparison.OrdinalIgnoreCase));
}
