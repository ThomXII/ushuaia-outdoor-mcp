using System.Net;
using System.Text;
using Microsoft.Extensions.Logging.Abstractions;
using UshuaiaOutdoor.Services;

namespace UshuaiaOutdoorMcp.Tests.TestSupport;

/// <summary>
/// Reemplaza a Open-Meteo: un <see cref="HttpMessageHandler"/> que contesta en memoria y anota cada request.
/// El <see cref="HttpClient"/> no tiene ningún handler de red debajo, así que es imposible salir a internet;
/// además la BaseAddress usa el dominio reservado <c>.invalid</c> (RFC 6761), que nunca resuelve.
/// </summary>
public sealed class FakeOpenMeteo(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> respond)
    : HttpMessageHandler
{
    public static readonly Uri BaseAddress = new("https://open-meteo.invalid/");

    public List<Uri> Requests { get; } = [];

    /// <summary>Query string del último request (sin decodificar), por ejemplo "latitude=-54.671&amp;...".</summary>
    public string LastQuery => Requests.Count > 0
        ? Requests[^1].Query.TrimStart('?')
        : throw new InvalidOperationException("No se hizo ningún request a Open-Meteo.");

    public static FakeOpenMeteo RespondingWithFixture(string fixtureName) =>
        RespondingWith(HttpStatusCode.OK, TestFiles.Read(fixtureName));

    public static FakeOpenMeteo RespondingWith(HttpStatusCode status, string body, string mediaType = "application/json") =>
        new((_, _) => Task.FromResult(
            new HttpResponseMessage(status) { Content = new StringContent(body, Encoding.UTF8, mediaType) }));

    public static FakeOpenMeteo Throwing(Exception exception) => new((_, _) => throw exception);

    /// <summary>Nunca contesta: el request queda colgado hasta que lo cancelen (timeout o el que llama).</summary>
    public static FakeOpenMeteo NeverResponding() => new(async (_, ct) =>
    {
        await Task.Delay(Timeout.Infinite, ct);
        throw new InvalidOperationException("Inalcanzable");
    });

    /// <summary>El <see cref="OpenMeteoClient"/> real, conectado a este handler falso.</summary>
    public OpenMeteoClient CreateClient(TimeSpan? timeout = null)
    {
        var http = new HttpClient(this) { BaseAddress = BaseAddress };
        if (timeout is TimeSpan t) http.Timeout = t;
        return new(http, NullLogger<OpenMeteoClient>.Instance);
    }

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
    {
        Requests.Add(request.RequestUri!);
        ct.ThrowIfCancellationRequested();
        return respond(request, ct);
    }
}
