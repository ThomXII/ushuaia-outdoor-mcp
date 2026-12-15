using System.Text.Json;
using UshuaiaOutdoor.Models;

namespace UshuaiaOutdoor.Services;

/// <summary>Lee el catálogo de rutas desde Data/trails.json.</summary>
public class TrailRepository
{
    private readonly List<Trail> _trails;

    /// <summary>Catálogo real: Data/trails.json junto al ejecutable (es el constructor que usa DI).</summary>
    public TrailRepository() : this(Path.Combine(AppContext.BaseDirectory, "Data", "trails.json")) { }

    /// <summary>Catálogo desde otro archivo (los tests cargan un trails.json propio, no el real).</summary>
    public TrailRepository(string path)
    {
        var json = File.ReadAllText(path);
        _trails = JsonSerializer.Deserialize<List<Trail>>(json,
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true }) ?? [];
    }

    public IReadOnlyList<Trail> GetAll(string? type = null) =>
        string.IsNullOrWhiteSpace(type)
            ? _trails
            : _trails.Where(t => t.Type.Equals(type.Trim(), StringComparison.OrdinalIgnoreCase)).ToList();

    public Trail? Find(string idOrName)
    {
        var q = idOrName.Trim();
        return _trails.FirstOrDefault(t => t.Id.Equals(q, StringComparison.OrdinalIgnoreCase))
            ?? _trails.FirstOrDefault(t => t.Name.Contains(q, StringComparison.OrdinalIgnoreCase));
    }
}
