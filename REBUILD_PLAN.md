# HORUS Cross-Platform Rebuild Plan

## Objective

Replace the single-file Windows Python prototype and opaque bundled executable with a source-built ransomware-focused product for Windows and Linux. Its core job is early warning when ransomware-like file activity reaches a canary, followed by evidence-backed, policy-controlled response. It should be testable at OS boundaries, safe by default, explicit about uncertainty, and supportable across a documented platform matrix. A later goal is to expose HORUS capabilities as a microservice consumed by SentinelForge.

## Proposed technology and deployment model

- **Language/runtime:** C# on a supported .NET release. Pin SDK, target framework, and dependencies when the foundation milestone starts.
- **Shared core:** OS-independent domain and application projects; deterministic correlation and policy logic.
- **Operating systems:** Windows and Linux as first-class targets with separate adapters and integration suites.
- **Background host:** Windows Service on Windows; systemd service on Linux.
- **Desktop management:** Avalonia cross-platform UI, communicating with the host through authenticated local IPC. UI is not privileged.
- **Packaging:** signed/reproducible Windows installer and Linux packages after service installation, upgrade, and recovery behavior stabilize.

Keep a modular monolith for the initial product. Design bounded modules and versioned contracts so a later SentinelForge integration can extract selected capabilities without rewriting detection logic. Avoid distributed deployment, network APIs, tenancy, and remote control until SentinelForge's actual integration and security requirements are defined. Never leak platform-specific concepts into shared domain logic.

## Proposed repository layout

```text
src/
  Horus.Domain/                    alerts, canaries, evidence, policy models
  Horus.Application/               use cases, correlation, host interfaces
  Horus.Infrastructure/             configuration, persistence, audit logging
  Horus.Platform.Windows/           Event Log, ACL/SACL, process/service adapter
  Horus.Platform.Linux/             audit source, permissions, process/systemd adapter
  Horus.Service/                    Windows service host
  Horus.Daemon/                     Linux/systemd host
  Horus.Desktop/                    Avalonia management UI
  Horus.Contracts/                  versioned alert/event DTOs for future integration
tests/
  Horus.Domain.Tests/
  Horus.Application.Tests/
  Horus.Platform.Windows.Tests/
  Horus.Platform.Linux.Tests/
docs/
  architecture/                     decisions, threat model, data flows
  operations/                       install, upgrade, recovery, troubleshooting
  security/                         review findings, policy, limitations
```

Share abstractions and business rules, not OS implementation. Keep Windows and Linux privilege operations behind narrow interfaces, with explicit capability/health reporting.

## Ransomware protection scope

### Initial product scope

- Deploy and verify decoy files in administrator-selected locations.
- Detect canary access/modification with the strongest supported OS event source and report monitoring health accurately.
- Correlate canary events with relevant process/file activity into a ransomware-suspicion alert, retaining evidence and uncertainty.
- Provide operator-guided investigation and configurable, auditable containment after the detection pipeline is trustworthy.
- Support safe canary repair/removal and clear recovery steps.

### Not the goal

HORUS is not a general EDR, antivirus, malware scanner, exploit-prevention engine, vulnerability-management product, compliance suite, or fleet-management service. Do not add broad process/network telemetry or unrelated security controls without a specific ransomware use case, threat-model update, and privacy review.

## Detection design and platform boundaries

1. Parse platform events into a versioned normalized model containing timestamp, event source, object/canary identity, process identity when available, and provenance.
2. Correlate events with enrolled canaries and ransomware-relevant surrounding activity, deduplicate, handle event replay/gaps, and produce evidence-backed suspicion alerts with confidence or an explicit unknown state.
3. Keep event-source readiness visible. Permission denied, missing audit rules, unsupported features, and event loss must produce degraded/unhealthy status rather than silent fallback.
4. Hash/integrity monitoring may provide a secondary signal, but cannot identify which process modified a file.

| Concern | Windows adapter | Linux adapter |
| --- | --- | --- |
| Event source | Windows Security Event Log; required audit policy documented and health-checked | Linux Audit (`auditd`) where available and configured; audit rule setup/permissions/loss monitored |
| File permissions/auditing | Windows ACL/SACL APIs | POSIX ownership/mode and supported audit mechanisms |
| Process identity | PID plus validated process metadata at event time | PID plus validated `/proc` metadata at event time; account for PID reuse and namespace/container context |
| Host lifecycle | Windows Service | systemd unit |
| Optional isolation | separately reviewed Windows network adapter policy | separately reviewed firewall/network policy; retain a documented recovery path |

Linux inotify/fanotify-style filesystem notifications must not be represented as process attribution unless the chosen API and implementation demonstrably provide and validate it. Audit event collection is dependent on kernel, audit daemon, policy, privileges, and distribution configuration; support must be tested on named distributions and versions.

## Core workflows

### Enrollment and health

1. Administrator selects protected paths and policy; HORUS shows a dry-run summary of planned file and OS-policy changes.
2. Preflight checks platform support, privileges, audit capabilities/configuration, disk space, and conflicts.
3. Enrollment creates uniquely identified canaries with restrictive permissions, records ownership and prior system state, and verifies expected monitoring.
4. Partial enrollment or unavailable monitoring is reported as degraded; it is never marked healthy by assumption.
5. Repair/uninstall reverses only changes HORUS can prove it made. Do not overwrite or remove unrelated user/system policy.

### Alert and response

1. A platform adapter emits normalized evidence.
2. Shared correlation rules match evidence to enrolled canaries and produce an alert.
3. Policy evaluates a separate response decision. Observe-only is the default.
4. UI shows trigger, evidence, uncertainty, and proposed/completed actions.
5. Action execution is explicit, idempotent, bounded, and audited. Recovery instructions are available before enabling host isolation.

## Security and reliability requirements

- Least privilege: privileged work stays within the service/daemon; UI-to-host IPC is authenticated, access-controlled, and request-validated.
- Safe defaults: no automatic process termination, user logoff, shutdown, or network isolation.
- No process-name allowlist as a trust boundary. Narrow exceptions are policy, not hard-coded bypasses.
- Resilience to event-source restart, log rollover, event backlog/loss, duplicates, clock changes, PID reuse, permission changes, disk full, and process restart.
- Versioned/validated configuration, restrictive file permissions, schema migration, and explicit data-retention behavior.
- Structured, tamper-aware local audit trail with privacy minimization and documented access/retention controls.
- No shell command concatenation for privileged operations; use direct, validated APIs and bounded requests.
- Supported OS versions, required privileges, event requirements, limitations, and recovery steps are documented per release.

## Phases and deliverables

### Phase 0 — requirements and threat model

Confirm target users, Windows and Linux versions/distributions, daemon/UI packaging, audit source expectations, response scope, privacy/retention, and attacker assumptions. Inventory legacy behavior as input, not a promise to reproduce. Deliver threat model, requirements, OS support matrix, and architecture decisions.

### Phase 1 — source/build foundation

**Started:** the .NET 10 solution, shared domain/application projects, Windows/Linux adapter boundaries, observe-only host, nullable reference types, warnings-as-errors, deterministic builds, and generated-output ignores are in place. The host does not yet monitor canaries. Remaining work: CI on Windows/Linux, dependency inventory, and dedicated test projects. Deliver reproducible cross-platform builds with no privileged operations.

### Phase 2 — ransomware detection domain and event pipeline

**Started:** canary/access/alert domain models and a shared alert service exist. Basic cross-platform `FileSystemWatcher` notifications can report file changes/deletes/renames for explicitly supplied files. Remaining: event normalization, deduplication, evidence provenance/health models, fixture coverage, and stronger platform event integrations. Filesystem notifications do not report process identity and can be lost; they are an early prototype path, not the intended production sensor.

### Phase 3 — observe-only platform adapters

Implement read-only Windows Event Log and Linux audit adapters with cancellation, checkpointing/replay, reconnect, loss/degraded health, and permission diagnostics. Validate in disposable Windows and named Linux VMs. Deliver observe-only service/daemon; no host-modifying action. The current generic filesystem watcher does not satisfy this phase.

### Phase 4 — canary lifecycle and configuration

Implement dry-run, enroll, verify, repair, persistence, safe removal, and configuration migration separately for each platform. Validate permissions, ownership, rollback, restart, and partial failure. Deliver managed canaries and truthful health status.

### Phase 5 — local management and packaging

Implement authenticated IPC, Avalonia configuration/alerts/health/audit UI, Windows Service and systemd lifecycle, install/upgrade/uninstall, recovery, and platform-specific operator documentation.

### Future phase — SentinelForge integration

After the local product and detection contracts are stable, define the SentinelForge consumer requirements: deployment boundary, identity/authentication, tenant model, data minimization, delivery semantics, availability, versioning, and ownership of response actions. SentinelForge currently defines `sentinelforge.events.v1.Event` in its Protobuf schema and a JSON `/v1/events` gateway shape; its file events include path and optional best-effort process identity. Prefer mapping to or consuming this existing versioned contract rather than creating a competing endpoint telemetry schema. Confirm whether HORUS should consume SentinelForge file events, publish HORUS-specific detections, or both before committing to a service API. Then extract only the necessary HORUS capabilities behind a versioned service contract, with authorization and audit controls. Do not make the endpoint protection daemon depend on SentinelForge connectivity for local detection or safe operation. See [SentinelForge integration notes](./docs/integration/SENTINELFORGE.md).

### Phase 6 — ransomware containment actions

Consider ransomware-process termination only after event-time identity validation, PID race analysis, policy review, and VM fault injection. Network isolation is opt-in, platform-specific, separately reviewed, and must include recovery and management-channel safeguards. Prefer targeted, reversible containment to broad host disruption. Keep logoff/shutdown out of initial releases unless separately justified and reviewed.

### Phase 7 — release readiness

Complete threat-model and code review, OS integration matrix, installer upgrade/removal tests, signing, SBOM, vulnerability-response process, privacy/retention docs, and limitations. Do not label the product industry-grade until the evidence and operational process support that claim.

## Quality gates

- Shared domain/application code builds and runs on both target OSes without OS-specific dependencies.
- Each adapter has documented capability detection, privilege requirements, failure modes, and integration coverage on named VM images.
- Detection outcomes are reproducible from retained evidence, distinguish certainty from unknown, and do not silently suppress events.
- Defaults are observe-only. No consequential response is taken on ambiguous evidence.
- Install, upgrade, repair, and uninstall preserve unrelated configuration and user files.
- Release artifacts are traceable to source, build environment, dependencies, and commit.
- Documentation clearly lists supported operating systems, audit configuration, required privileges, limitations, and recovery steps.

## Cleanup policy

Removed from the active root: opaque `ProcessSuite.exe`, bundled shaded JAR, and obsolete `original_pom.txt`. They were not reproducible from available source and were unrelated to the selected .NET architecture. Historical reports, diagrams, slides, and the legacy [HORUS.py](./HORUS.py) source are retained for reference until an explicit archive/removal decision; the prototype should not be used as a security baseline.

## Decisions to lock before implementation

1. Approve C#/.NET and Avalonia, or choose a different language/UI stack.
2. Specify exact Windows versions and Linux distributions/versions for the support matrix.
3. Confirm service/daemon plus separate desktop UI as the deployment model.
4. Confirm observe-only as the initial response mode (recommended).
5. Define SentinelForge's expected integration model and boundaries before designing the future service deployment.
6. Decide whether historical academic documents and the legacy prototype should remain in this repository or move to an archive.

## Legacy behavior inventory

The Python prototype has a Tkinter GUI, hidden canary deployment, Windows SACL setup, Security Event 4663 monitoring, hash polling, and configurable process kill/network disable/logoff/shutdown actions. Process kill and network disable are enabled by default. Its trusted-process list and event parsing are not a production policy. Preserve only behaviors supported by validated cross-platform requirements.
