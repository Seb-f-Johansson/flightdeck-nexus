# Windows companion

The companion is an out-of-process Windows application that reads the user aircraft through the official MSFS SimConnect managed API and posts version 1 telemetry to Flightdeck Nexus every second.

## Run

1. Install the Microsoft Flight Simulator SDK so the managed SimConnect assembly is available.
2. Set `FLIGHTDECK_URL` and the same `FLIGHTDECK_BRIDGE_TOKEN` used by the local EFB service.
3. Run `build.ps1`, then start `publish/FlightdeckNexus.Companion.exe` while MSFS is running.

The window reports the simulator connection, aircraft, fuel, delivery status, and GSX observer status. Minimizing it sends it to the notification area.

## GSX boundary

GSX does not provide a stable general-purpose out-of-process service API. The companion observes an optional `gsx-state.json` written beside the executable by a separately installed, GSX-version-specific LVar/WASM adapter. Files older than 15 seconds are rejected as stale. The companion never starts or controls GSX services.

Example observer payload:

```json
{
  "boarding": { "status": "active", "progress": 42 },
  "fuel": { "status": "completed", "progress": 100 },
  "catering": { "status": "waiting" }
}
```

Generated `publish/` and licensed SimConnect binaries are intentionally excluded from source control.
