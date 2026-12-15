using System.Text.Json;
using UshuaiaOutdoor.Models;

namespace UshuaiaOutdoor.Services;

/// <summary>Lee el catálogo de rutas desde Data/trails.json.</summary>
public class TrailRepository
{
    private readonly List<Trail> _trails;

    public TrailRepository()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "Data", "trails.json");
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
