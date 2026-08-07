# Flightdeck EFB — Phase 1

A local-first electronic flight bag and airline-operations simulation platform.

See [INTEGRATIONS.md](INTEGRATIONS.md) for the verified status and external prerequisites of every provider connection.

The buildable Windows SimConnect bridge and setup guide are in [companion-windows](companion-windows/README.md).

## Run

Use the bundled Node runtime or any Node 20+ installation:

```powershell
node server.js
```

Open `http://localhost:4173`.

## Current vertical slice

- Unified Home, Flight, Turnaround, Airports, Paperwork and Settings navigation
- Persistent local preferences and active-flight lifecycle
- Planned → active → completed flight-state workflow
- Source-health states for connected, simulated, stale, disconnected and unconfigured data
- Versioned and authenticated local simulator telemetry contract
- Live simulator clock, aircraft identity, position, fuel and GSX-state ingestion
- Airbus and Boeing scope with universal EASA/FAA-style paperwork target
- Working OFP, release, loadsheet/LMC, fuel, technical-log and conditional-form pack
- PIN acceptance with signer identity, revision hash, audit history and amendment invalidation
- Durable postflight reports with route, actuals, fuel variance, passenger reconciliation, cost and paperwork status
- Deterministic 162-passenger manifest with bags, connections, priority and assistance needs
- Dependency-aware parallel turnaround services
- Passenger boarding, baggage and fuel progress
- ATC slot, late-connection and payload events
- Operational decisions with time and cost consequences
- Aircraft release gate
- Switchable live local-time and simulator-time authority
- Read-only GSX observer contract, normalized service events, and timestamped audit trail
- Airport workspace for simulator weather, provider-specific ATIS, SimBrief NOTAMs, runways and frequencies
- Provenance and freshness labels; unavailable feeds never silently fall back to another provider
- Live public VATSIM ATIS adapter and authenticated SayIntentions weather/ATIS adapter
- SimBrief origin/destination-driven Airport selector with honest missing-navdata states
- SimBrief OFP NOTAM extraction limited to the active origin and destination briefing
- Manual VATSIM/IVAO TOBT, TSAT and CTOT entry
- SimBrief OFP normalization for schedule, taxi times and required fuel
- Real latest-OFP retrieval by SimBrief Pilot ID or username
- Review-before-activation flow with persisted flight identity, route, aircraft, schedule and fuel

## Next integrations

Phase 2 now includes real SimBrief latest-OFP import and active-flight creation. Next is the native MSFS companion for simulator time, weather, fuel and GSX LVars, followed by live ATIS providers, aircraft profiles, persistent flight reports and a licensed live NOTAM source. Until those bridges are connected, demonstration observations remain explicitly labelled.

## Companion contract

The EFB accepts version 1 telemetry at `POST /api/telemetry` using `Authorization: Bearer <FLIGHTDECK_BRIDGE_TOKEN>`. Copy `.env.example` to `.env` or set the variables in the launch environment. `companion/demo-bridge.js` exercises the exact contract that the native SimConnect/GSX reader will implement. Telemetry is deliberately ephemeral; flight records are persisted separately.

`companion/msfs-mapper.js` defines the required SimVars and converts raw SimConnect snapshots into the telemetry contract, including unit-safe fuel conversion and flight-phase derivation. GSX service states in telemetry are deduplicated and applied to the live Turnaround board with a timestamped audit source.

GSX remains the service authority. Turnaround observes service-state LVars and never initiates GSX actions.
