using System.Text.Json;

namespace FlightdeckNexus.Companion;

// GSX does not expose a stable out-of-process API. This observer reads an optional
// state file produced by an installed, version-specific LVar/WASM adapter.
public sealed class GsxStateReader
{
    private readonly string path;
    public GsxStateReader(string? path = null) => this.path = path ?? Path.Combine(AppContext.BaseDirectory, "gsx-state.json");

    public IReadOnlyDictionary<string, ServiceState>? Read()
    {
        if (!File.Exists(path)) return null;
        try
        {
            var age = DateTime.UtcNow - File.GetLastWriteTimeUtc(path);
            if (age > TimeSpan.FromSeconds(15)) return null;
            return JsonSerializer.Deserialize<Dictionary<string, ServiceState>>(File.ReadAllText(path), new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        }
        catch { return null; }
    }
}
