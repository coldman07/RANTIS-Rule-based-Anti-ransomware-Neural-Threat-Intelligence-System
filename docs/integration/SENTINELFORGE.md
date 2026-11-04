# SentinelForge integration boundary

This note records compatibility requirements for a future HORUS integration with the local SentinelForge project at `C:/Users/Vibhu/Documents/SentinelForge`. It is a design reference, not an implemented connector or an API commitment.

## Existing SentinelForge contract

The inspected SentinelForge repository is an early-development cross-platform EDR project. Its endpoint sensors are Rust (Windows ETW and Linux eBPF); its gateway is Go; its event contract is Protobuf at `proto/events/v1/event.proto`. The Go gateway currently accepts a JSON representation at `POST /v1/events`, validates `schema_version` as `1.0`, and requires exactly one details object matching the event category. The Protobuf schema is the authoritative planned wire contract; gateway authentication and gRPC/mTLS remain planned in that repository.

Relevant file event fields in `sentinelforge.events.v1.Event`:

- envelope: `event_id`, RFC3339 timestamp, host identity/OS/agent version, category `file`, action, schema version `1.0`, and raw source;
- `file`: path, file type, hash, size, flags, bytes written, and optional process reference;
- `file.process`: PID and process name/path when the endpoint sensor can resolve them.

The current gateway JSON form uses lower snake_case names, for example `file.path` and `file.process.pid`.

## HORUS design constraints

1. Do not duplicate SentinelForge's general-purpose Windows/Linux process and file sensors when HORUS runs as part of that platform. Prefer using SentinelForge's file telemetry as an input to canary-specific detection.
2. Keep HORUS's standalone endpoint mode possible. Its local canary detection must continue when SentinelForge, its gateway, or network connectivity is unavailable.
3. Treat process identity as best-effort evidence, not a guarantee. HORUS's current filesystem-notification source cannot provide process identity; do not fabricate a PID or process path.
4. Preserve the original event ID, timestamp, host, source, and process evidence when correlating events. HORUS alert records should point to the contributing event IDs rather than rewriting source evidence.
5. Map interoperable file observations to the existing versioned Protobuf contract where they genuinely fit. Do not add HORUS-only fields to the shared envelope without a versioned schema change agreed in SentinelForge.
6. Keep response ownership explicit. A future integration must decide whether SentinelForge or HORUS authorizes/executes containment so duplicate or conflicting actions cannot occur.
7. Do not target the current unauthenticated development gateway as a production integration. Define authenticated transport, authorization, tenancy, retention, delivery/retry, backpressure, and compatibility policy first.

## Open integration choice

Before building the future microservice, decide whether the design is:

- **HORUS as a detector:** consume normalized SentinelForge file events and emit evidence-linked ransomware/canary detections;
- **HORUS as a sensor:** publish canary-specific file observations through the existing SentinelForge event contract; or
- **Hybrid:** keep local detection available while optionally exporting observations/detections to SentinelForge.

The detector or hybrid path is the better fit for the current SentinelForge agent architecture, but must be confirmed against the desired SentinelForge workflows. The contract should be shared through the `.proto` definition or generated/client artifacts, not maintained as an independently drifting copy.

## Current state

HORUS does not yet connect to SentinelForge. Its local `FileSystemWatcher` prototype observes explicit canary files and emits local alerts only. It neither provides process attribution nor serializes SentinelForge events. The next work should prioritize the local canary lifecycle and reliable platform-specific evidence sources; integration can follow once the shared contract and response ownership are agreed.
