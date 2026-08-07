# Integration readiness

Flightdeck Nexus separates working integrations, application-side adapters, and external prerequisites. An unavailable provider must never be represented as live data.

| Integration | Current state | Evidence / next external requirement |
|---|---|---|
| SimBrief | Working | Latest OFP is retrieved by Pilot ID or username, normalized, reviewed, activated and persisted. Airport NOTAMs are extracted from the OFP. |
| VATSIM ATIS | Working | Public AFV ATIS feed is normalized with provider provenance and offline-station handling. |
| SayIntentions | Adapter ready | `getWX` is implemented server-side. Set `SAYINTENTIONS_API_KEY`; the key is never sent to the browser. |
| IVAO ATIS | Not connected | No supported interface has been verified. The UI reports this explicitly. |
| MSFS | Windows companion built | The out-of-process tray companion reads the official SimConnect aircraft variables, derives flight phase and simulator UTC, and publishes authenticated telemetry. The executable builds and launches; live-simulator validation still requires MSFS to be running. |
| GSX | Observer boundary ready | Boarding, fuel, catering, baggage, cleaning and deboarding states drive the Turnaround board. The Windows companion rejects stale observer data, but a GSX-version-specific LVar/WASM adapter is still required because GSX has no stable general-purpose external service API. |
| Navigraph charts/navdata | Not connected | Requires approved Navigraph client credentials, subscription-aware authorization and compliance review. No chart data is copied or simulated. |
| Virtual Performance Tool | Not connected | Requires the provider's documented API contract and an API credential. No takeoff/landing results are estimated by Flightdeck Nexus. |
| Live arbitrary-airport NOTAMs | Not connected | Active-flight origin/destination NOTAMs come from SimBrief. A separate live service requires an authoritative/licensed provider. |

## Local companion security

- Set a long random `FLIGHTDECK_BRIDGE_TOKEN` outside source control.
- The default `local-development` token is for local contract testing only.
- Provider credentials belong in the local service environment, never browser storage or committed files.
- Telemetry is ephemeral; completed reports and user settings are the durable record.

## Native companion handoff

The native Windows reader should:

The source in `companion-windows/` now implements the native handoff:

1. Read the required aircraft SimVars through the official managed SimConnect interface.
2. Derive simulator time, fuel, aircraft identity, position and flight phase.
3. Observe optional version-specific GSX state without initiating GSX actions.
4. POST version 1 telemetry to `/api/telemetry` with the configured bearer token every second.
5. Reconnect after failure and reject stale GSX observer data.
