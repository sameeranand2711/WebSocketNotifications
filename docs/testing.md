# Testing

All .NET projects target `net10.0`. The supported and required test runtime for V1 is .NET 10 with the current servicing update.

## Automated suites

The xUnit project mirrors the production responsibilities:

- `Contracts`: envelope validation, defensive copies, UTC timestamps, and expiry boundaries
- `Configuration`: defaults, configuration binding, valid ranges, and deferred validation
- `Connections`: lifecycle, multiple connections per user, subscription cleanup, bounded policies, sender/receiver ownership, failure, fragmentation, size limits, concurrency, and heartbeat
- `Delivery`: route union/deduplication, expiry, serialization, buffer isolation, ordering, and programmatic hub behavior
- `Protocol`: opaque-key authorization, batch subscribe/unsubscribe, duplicate handling, atomic denial, heartbeat pong, malformed input, and application messages
- `Hosting`: DI registration, optional source behavior, authentication/identity boundaries, TestServer WebSockets, and authenticated/anonymous HTTP/1.1 and HTTP/2 WebSocket connections over real Kestrel
- `Diagnostics`: active-state gauges and routing, buffering, size, subscription-command, and WebSocket-send counters
- `Samples`: Kafka adapter handoff/failure propagation and producer API routing, validation, key, and receipt behavior

The Next.js tests cover protocol parsing, reconnect-loop deduplication, resubscription, unsubscribe behavior, intentional disconnect, heartbeat pong, notification dispatch, stale socket events, and canceled timer callbacks. Heartbeat tests also force the immediate-pong interleaving during enqueue and verify that rejected pings leave no pending probe.

## Commands

From the repository root:

```powershell
dotnet restore WebSocketNotifications.slnx --locked-mode
dotnet build WebSocketNotifications.slnx --configuration Release --no-restore
dotnet test WebSocketNotifications.slnx --configuration Release --no-build --no-restore
```

Frontend validation:

```powershell
cd samples/clients/websocket-notifications-nextjs
npm ci
npm audit --audit-level=high
npm test
npm run typecheck
npm run build
```

## Package validation

The release package enables NuGet package validation, portable symbols, Source Link, and deterministic CI build metadata. Build it, inspect its exact contents, and consume it from a clean temporary ASP.NET Core application:

```powershell
dotnet pack src/WebSocketNotifications/WebSocketNotifications.csproj --configuration Release --no-build --no-restore --output artifacts/packages/current
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/inspect-package.ps1
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/run-package-smoke-test.ps1
```

The inspection requires one `.nupkg` and one `.snupkg`, the `net10.0` library and XML documentation, MIT/project/repository metadata, the GitHub Source Link mapping, and no package dependencies. The smoke runner copies a standalone project outside the repository, restores `WebSocketNotifications` only from the local package directory, and proves custom authentication, user resolution, DI registration, endpoint mapping, and direct-user WebSocket delivery without a project reference. Before publishing, it subscribes and verifies the matching acknowledgement so a completed transport handshake cannot race connection registration.

## Continuous integration

`Build, test, and package` performs a locked audited restore, warning-free Release build, all .NET tests with skipped tests configured as failures, package validation/inspection/smoke testing, dependency audit, JavaScript tests, TypeScript checking, and the optimized Next.js build. It retains both NuGet artifacts.

`Multi-host Kafka E2E` runs the real broker scenario in a separate required job and retains `.e2e` diagnostics on failure. Both workflows run for V1 stage/cumulative pushes and pull requests targeting `main`; caches contain dependencies only, never generated build output.

## Integration coverage

ASP.NET Core TestServer tests use real WebSocket connections to verify authenticated connection setup, direct delivery to multiple connections, FIFO delivery, authorized subscription routing, and local routing behavior across two host instances. Sample integration tests exercise real KafkaHighThroughput adapter types and the generated per-process group configuration without needing a running broker.

## Live end-to-end validation

Docker Desktop must be running. The multi-host runner creates a unique Kafka topic and proves:

- two hosts in one shared group receive only one copy between them (negative control)
- two hosts in independent namespaced groups each receive one copy
- one host continues after its peer stops
- a restarted host with a new group does not replay a notification emitted while offline

It waits for Kafka partition-assignment readiness before connecting clients or publishing:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/run-multi-host-e2e.ps1
```

Expected final line:

```text
MULTI-HOST E2E PASSED: shared-group negative control, independent fan-out, host continuity, and no-replay restart (...)
```

On success the runner removes its processes, topic, Kafka container, and per-run log directory. On failure it keeps the ignored per-run logs under `.e2e` for diagnosis. Pass `-LeaveKafkaRunning` to retain the Kafka container for subsequent sample use.

## Performance and soak validation

The dependency-free console harness under `benchmarks/WebSocketNotifications.Performance` exercises the actual registry, router, bounded buffer, dispatcher, metrics, and sender implementations. It simulates independent local servers receiving the same source notification and supports slow clients, churn with resubscription, a source pause, one server restart, and graceful shutdown. It writes a machine-readable JSON result when `--output` is supplied.

```powershell
dotnet run --project benchmarks/WebSocketNotifications.Performance --configuration Release --no-build -- `
  --servers 4 `
  --connections-per-server 100 `
  --subscriptions-per-connection 8 `
  --message-rate 50 `
  --payload-bytes 4096 `
  --slow-client-percent 5 `
  --slow-send-delay-ms 250 `
  --buffer-capacity 32 `
  --churn-percent 5 `
  --churn-interval-seconds 10 `
  --duration-seconds 600 `
  --source-interruption-seconds 10 `
  --output artifacts/performance/result.json
```

This is a repeatable routing and resource-pressure harness, not a network-capacity benchmark. The real Kafka and WebSocket boundary remains covered by `scripts/run-multi-host-e2e.ps1`. See [performance and soak validation](performance-soak.md) for the exact tested topology, results, interpretation, and limits.

## Current review remediation evidence (2026-12-04)

These results apply to the local, unreleased remediation of RC.2, not the historical September artifact:

- Locked .NET restore and dependency audit: PASS.
- Release solution build: PASS, zero warnings and errors.
- Full .NET suite: 147 passed, zero failures or skips.
- Targeted heartbeat and real HTTP/1.1/HTTP/2 authentication/delivery cases: 11 passed. The immediate-pong and HTTP/2 cases failed against the original implementation before the fixes.
- Browser client suite: 9 passed, including three new stale-socket/timer regressions that failed before the fixes.
- Refreshed client lockfile audit: zero vulnerabilities, without overrides, suppressions, or lowered thresholds. Next.js is 16.5.0, sharp is 0.35.6, and source-map-js is 1.3.0.
- NuGet package and symbols inspection: PASS.
- Clean external ASP.NET Core consumer using only the packed package: PASS.
- Real multi-host Kafka E2E: PASS, run `8bf3046803ca43009da2006352cdbbf8`, including the shared-group negative control, independent fan-out, host continuity, broker recovery, and no-replay restart. Temporary broker and processes were cleaned up.
- Clean client install from the refreshed lockfile: PASS; installed dependency audit reports zero vulnerabilities.
- Strict TypeScript checking and optimized Next.js 16.5.0 production build: PASS.

Stable publication is not approved by these local results. CI must run on the final commit; owner testing, prerelease consumer feedback, and publication approval remain pending. No new multi-hour soak on target production hardware or real-network capacity result is claimed. The documented routing envelope and deployment-specific load-test recommendation still apply. The historical quality score is not recalculated or treated as a release gate.

## Historical RC.2 release evidence (2026-09-15)

- Candidate: `WebSocketNotifications` `1.0.0-rc.2`, validated 2026-09-15
- 141 .NET tests passing on .NET 10 with no skips
- 6 Node tests passing
- Locked .NET restore and npm install/audit passing with no reported vulnerabilities
- Strict TypeScript check passing
- Next.js optimized production build passing
- Real Kafka shared-group negative control and independent two-host fan-out passing
- Real Kafka host-continuity, broker stop/restart recovery, and no-replay restart scenarios passing
- Release .NET 10 build with zero warnings and errors
- `WebSocketNotifications.1.0.0-rc.2.nupkg` and `.snupkg` inspection passing
- Clean external ASP.NET Core application restore and authenticated WebSocket exchange using only the packed RC.2 package passing
- Repeatable 1/2/4-server fan-out load matrix passing with bounded queues and zero final active resources
- Sustained four-server slow-client/churn soak passing
- Final-release quality score: 97/100; every mandatory V1 gate passes

No coverage percentage or universal throughput claim is published for V1. The performance harness records only the tested local routing envelope on its documented machine and does not replace deployment-specific load testing.
