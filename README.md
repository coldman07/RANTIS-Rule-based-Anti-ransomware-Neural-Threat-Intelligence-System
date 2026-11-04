# HORUS

HORUS is a cross-platform **ransomware protection** project focused on early warning from monitored decoy files (canaries), evidence-backed alerts, and carefully controlled response. It targets **Windows and Linux** with a shared detection core and explicit operating-system adapters. HORUS is initially a standalone product, with a future goal of being consumable as a microservice by SentinelForge. It is not intended to be a general endpoint-security suite.

> **Status: prototype / rebuild planning.** The current implementation has not been independently validated as endpoint-protection software. Do not deploy it on a production device. Test only in disposable virtual machines. Automated process termination or network isolation can interrupt work and disconnect a device.

## Direction

The proposed implementation is **C# on modern .NET**, with a background service/daemon and a cross-platform desktop UI (proposed: Avalonia). The shared domain and detection logic will not depend on OS APIs. Windows and Linux integrations will be isolated behind platform interfaces, selected and validated at runtime. Keep the initial deployment as a modular monolith, while maintaining clear module boundaries and versioned contracts so detection/alert capabilities can later be extracted for SentinelForge. Compatibility is at the event-contract boundary; HORUS does not need to share SentinelForge's Rust implementation language. See the [SentinelForge integration notes](./docs/integration/SENTINELFORGE.md) and [REBUILD_PLAN.md](./REBUILD_PLAN.md).

HORUS should detect behavior consistent with ransomware activity, explain its evidence, and support safe, recoverable response. Canary interaction is a high-value signal, not proof that a process is ransomware. HORUS must not claim guaranteed prevention or certain attribution based on one signal.

## Current repository

- [HORUS.py](./HORUS.py) is the legacy Windows/Tkinter prototype. It combines canary management, Security Event Log monitoring, hash polling, and response actions; it is not the target architecture.
- The old `ProcessSuite` executable and bundled shaded JAR were opaque build artifacts with no source in this checkout and have been removed.
- `original_pom.txt` was an obsolete Java build note and has been removed.
- Academic reports, presentation, and diagrams are retained as historical material; they are not current product specifications.
- This project is licensed under GNU GPL v3; see [LICENSE](./LICENSE).

## Proposed architecture

```text
HORUS.Desktop (Avalonia)
          │ authenticated local IPC
          ▼
HORUS.Service / HORUS.Daemon ─────── structured local audit store
          │
  HORUS.Application + HORUS.Domain
  normalized events, canary correlation,
  evidence, health, response policy
          │ interfaces
          ├── HORUS.Platform.Windows
          │     Windows Event Log, ACL/SACL, process and service APIs
          └── HORUS.Platform.Linux
                audit event source, filesystem permissions,
                process identity, systemd integration
```

Linux event collection must distinguish **file-change observation** from **process attribution**: inotify reports filesystem activity but does not identify the process responsible. Attribution requires a separately configured and tested source such as Linux Audit (`auditd`), with explicit handling for missing permissions, rules, backlog/loss, and distribution differences. Neither platform should report healthy monitoring when its event source is unavailable.

Start as a modular monolith. Keep module APIs and alert/event schemas explicit and versioned; avoid coupling the domain to desktop UI, storage, or OS adapters. Do not add separately deployed services until the SentinelForge integration is ready to define real deployment, authentication, tenancy, and availability requirements.

## Ransomware-focused scope

- **In scope:** canary lifecycle and integrity; correlation of canary access with process/file events; ransomware-relevant alert evidence and confidence; monitoring health; operator-guided containment; auditable recovery.
- **Out of scope for the initial product:** antivirus/signature scanning, exploit prevention, general EDR telemetry, vulnerability management, compliance dashboards, fleet/cloud management, and automated forensic collection unrelated to canary-triggered incidents.
- **Response philosophy:** detect and explain first. Observe-only is the default. Optional containment actions are narrow, explicit, and designed around recovery from a false positive.

## Safety and reliability principles

1. Observe-only is the default; no automatic process kill, logoff, shutdown, or network changes.
2. Preserve event evidence and show uncertainty. A canary hash change alone cannot identify the writer.
3. Keep privileged operations in a narrowly scoped service/daemon; never elevate the UI wholesale.
4. Do not trust process names as a security boundary. Exclusions are narrow, documented, and visible.
5. Handle event gaps, duplicate/out-of-order events, restarts, permission failures, clock changes, and storage errors explicitly.
6. Track the OS configuration HORUS changes and restore only settings it can prove it owns.
7. Collect only necessary endpoint data, document retention, and protect local audit/configuration data.
8. Build releases reproducibly from source with a dependency inventory and traceable artifacts.

## Development

The first .NET foundation and a basic cross-platform filesystem-notification monitor are in place. The monitor accepts existing canary file paths and reports write/create, delete, and rename notifications. It does **not** enroll canaries, reliably attribute events to processes, or yet use Windows Security Event Log/Linux Audit. Filesystem notifications can be missed and should not be treated as a production-grade ransomware sensor.

Requirements: .NET 10 SDK. The repository pins the SDK feature-band baseline in [`global.json`](./global.json).

```powershell
dotnet restore Horus.sln
dotnet build Horus.sln --no-restore
dotnet run --project src/Horus.Service/Horus.Service.csproj -- monitor <canary-file> [<canary-file> ...]
```

Pass only dedicated decoy files as canaries, not ordinary user documents. Monitoring is observe-only: HORUS will not modify files, kill processes, or change network settings. Stop with Ctrl+C.

See [REBUILD_PLAN.md](./REBUILD_PLAN.md) for the implementation sequence and platform support decisions. The legacy prototype is for behavior discovery only.

## License

HORUS is licensed under GNU GPL v3. See [LICENSE](./LICENSE).
