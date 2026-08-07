# Integration readiness

Flightdeck Nexus separates working integrations, application-side adapters, and external prerequisites. An unavailable provider must never be represented as live data.

| Integration | Current state | Evidence / next external requirement |
|---|---|---|
| SimBrief | Working | Latest OFP is retrieved by Pilot ID or username, normalized, reviewed, activated and persisted. Airport NOTAMs are extracted from the OFP. |
| VATSIM ATIS | Working | Public AFV ATIS feed is normalized with provider provenance and offline-station handling. |
| SayIntentions | Adapter ready | `getWX` is implemented server-side. Set `SAYINTENTIONS_API_KEY`; the key is never sent to the browser. |
| IVAO ATIS | Not connected | No supported interface has been verified. The UI reports this explicitly. |
| MSFS | Contract and mapper ready | Telemetry schema, authentication, health, required SimVars and raw-value mapper are implemented. A Windows SimConnect transport still requires the MSFS SDK/runtime and live-simulator testing. |
| GSX | EFB integration ready | Boarding, fuel, catering, baggage, cleaning and deboarding states drive the Turnaround board when supplied by the companion. A native reader must map the installed GSX version's LVars into the documented contract. |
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

1. Read the SimVars listed in `companion/msfs-mapper.js` through SimConnect.
2. Read installed GSX service-state LVars without initiating GSX actions.
3. Pass raw values through `mapMsfsSnapshot()`.
4. POST version 1 telemetry to `/api/telemetry` with the configured bearer token every 1-5 seconds.
5. Back off on connection failure and never replay stale service transitions as new events.
