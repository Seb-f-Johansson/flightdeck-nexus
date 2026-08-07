using System.Net.Http.Headers;
using System.Net.Http.Json;

namespace FlightdeckNexus.Companion;

public sealed class TelemetryPublisher : IDisposable
{
    private readonly HttpClient client = new() { Timeout = TimeSpan.FromSeconds(4) };
    private readonly Uri endpoint;

    public TelemetryPublisher(string baseUrl, string token)
    {
        endpoint = new Uri(new Uri(baseUrl.TrimEnd('/') + "/"), "api/telemetry");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
    }

    public async Task PublishAsync(TelemetrySample sample, CancellationToken cancellationToken)
    {
        using var response = await client.PostAsJsonAsync(endpoint, sample, cancellationToken);
        response.EnsureSuccessStatusCode();
    }

    public void Dispose() => client.Dispose();
}
