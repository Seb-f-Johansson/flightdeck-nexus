namespace FlightdeckNexus.Companion;

public sealed record TelemetrySample(
    int version,
    DateTime capturedAt,
    DateTime simulatorTime,
    string source,
    Aircraft aircraft,
    Position position,
    Fuel fuel,
    bool onGround,
    bool enginesRunning,
    string phase,
    IReadOnlyDictionary<string, ServiceState>? gsx);

public sealed record Aircraft(string icao, string title, string registration);
public sealed record Position(double latitude, double longitude, double altitudeFt, double groundSpeedKt);
public sealed record Fuel(double totalKg);
public sealed record ServiceState(string status, double? progress = null);
