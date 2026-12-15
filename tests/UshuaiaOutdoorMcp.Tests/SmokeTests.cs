using UshuaiaOutdoor.Services;

namespace UshuaiaOutdoorMcp.Tests;

/// <summary>
/// Test trivial para validar el armado de la solución (proyecto de tests + referencia a src).
/// Los tests reales llegan en la Etapa 3.
/// </summary>
public class SmokeTests
{
    [Fact]
    public void ServerAssembly_IsReferenced()
    {
        var assembly = typeof(ConditionsEvaluator).Assembly;

        Assert.Equal("UshuaiaOutdoorMcp", assembly.GetName().Name);
    }
}
