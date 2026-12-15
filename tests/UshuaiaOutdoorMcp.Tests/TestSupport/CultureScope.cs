using System.Globalization;

namespace UshuaiaOutdoorMcp.Tests.TestSupport;

/// <summary>
/// Cambia la cultura actual mientras dura el <c>using</c>. Sirve para fijar es-AR (coma decimal, como la PC de
/// Thomas) y que los tests den lo mismo en Windows, en Linux y en CI, cuya cultura por defecto es otra.
/// </summary>
public sealed class CultureScope : IDisposable
{
    private readonly CultureInfo _previous = CultureInfo.CurrentCulture;
    private readonly CultureInfo _previousUi = CultureInfo.CurrentUICulture;

    public CultureScope(string name)
    {
        var culture = CultureInfo.GetCultureInfo(name);
        CultureInfo.CurrentCulture = culture;
        CultureInfo.CurrentUICulture = culture;
    }

    public static CultureScope Argentina() => new("es-AR");

    public void Dispose()
    {
        CultureInfo.CurrentCulture = _previous;
        CultureInfo.CurrentUICulture = _previousUi;
    }
}
