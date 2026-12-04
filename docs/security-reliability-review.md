# V1 security and reliability review

Stage 17 reviewed the cumulative multi-server, subscription-limit, runtime, and package changes against the V1 threat and lifecycle boundaries. Its conclusion was limited to that September snapshot. The December review subsequently reproduced a heartbeat race and HTTP/2 handshake rejection and found new client dependency advisories; the Stage 17 assessment is not a current release approval.

## December review remediation

- Heartbeat registration now precedes enqueue, preserving immediate matching pongs. Rejected pings clear their probe. Deterministic tests exercise both cases.
- The endpoint accepts GET and CONNECT with the same authorization requirement. Real Kestrel tests exercise authenticated delivery, anonymous rejection, and cleanup over HTTP/1.1 and HTTP/2.
- The browser client ignores obsolete socket events and invalidates canceled reconnect timers, with regression coverage for replacement connections and newer pending timers.
- The client dependency graph is refreshed rather than suppressing audit findings. Current audit and validation results are recorded in [testing](testing.md).

## Findings and evidence

- Direct routing identity is produced only by `IWebSocketUserResolver` after ASP.NET Core authorization. The client protocol has no command that mutates `UserIds`.
- Every requested subscription key is authorized before the registry is mutated. Batch denial remains atomic, and unsubscribe cannot add routing state.
- The notification wire frame contains delivery data only. It does not expose `UserIds`, `Subscriptions`, server identity, connection presence, or source-provider metadata.
- Compression remains disabled by default. Enabling it is an application decision because compressed attacker-controlled data sharing a compression context with secrets can create side-channel risk.
- Fragmented text is assembled only up to `MaxIncomingMessageSize`; binary and oversized input closes the socket. Per-connection subscription state, subscription-key length, and outgoing queues are bounded. Duplicate subscriptions are idempotent.
- Sender, receiver, and heartbeat tasks are owned by one connection session. Completion or failure of one cancels and awaits its siblings, completes the buffer, and removes registry state. Source cancellation and non-cancellation failure propagate to the host boundary.
- Metrics contain no user-controlled dimensions. Core and sample logs do not log payloads, tokens, subscription keys, or raw user IDs; operational connection logs use only the library-generated connection ID.
- Source-level fan-out remains provider-owned. No server identity or provider dependency was added to the core envelope or package.

The focused tests cover authenticated identity resolution, authorization-before-mutation, atomic limits, malformed/fragmented/binary/oversized messages, slow-client policies, send failure, source cancellation/failure, connection cleanup, and multi-host local routing. The real Kafka E2E additionally covers independent consumer groups, host loss, restart, and no replay.

## Development Rules review

- Required complexity: one internal metrics recorder wired through the existing connection, routing, protocol, and hosting components.
- Unnecessary complexity found: none.
- Abstractions justified: the existing application and provider boundaries remain justified; diagnostics adds no new interface.
- Abstractions removed or avoided: no exporter abstraction, metrics facade hierarchy, factory, or provider strategy was introduced.
- Concurrency concerns: active-state gauges are updated with atomic operations from registry mutations; existing registry locking, bounded buffers, and single-sender ownership remain unchanged.
- Performance concerns: instruments have no tags, recording is constant-time, and no payload serialization or allocation is added for metric dimensions.
- Public API concerns: none; the metrics implementation remains internal and the documented meter/instrument names are the consumer contract.
- Recommended simplifications: none for Stage 17; keep exporter selection and provider-specific readiness outside the core library.
