# Changelog

All notable changes to this project are documented here.

## Unreleased

### Fixed

- Register heartbeat probes before queueing pings so immediate matching pongs are acknowledged; clear probes for rejected pings.
- Accept authorized HTTP/2 WebSocket CONNECT handshakes alongside HTTP/1.1 GET upgrades.
- Ignore obsolete browser socket events and invalidate canceled reconnect timers to prevent duplicate connections.

### Changed

- Upgrade the sample to Next.js 16.5.0 and refresh locked dependencies to remediate the December audit findings.
- Add deterministic heartbeat regressions, real authenticated and anonymous Kestrel transport tests, and stale-socket/timer regressions.
- Separate historical RC.2 scores from current validation and outstanding publication requirements.

## [1.0.0-rc.2] - 2026-09-15

### Changed

- Selected source-level fan-out as the stable V1 multi-server architecture: every active WebSocket server independently receives cluster-wide notifications and performs local in-memory routing.
- Superseded the RC.1 single-server release assumption without adding distributed presence or server identity to the notification envelope.
- Added per-process Kafka consumer groups named `{application}.{environment}.{instance-id}` with an explicit instance override and an ephemeral startup identity fallback.
- Changed the hosted Kafka sample to start unseen groups at the live end and expose assignment-aware source readiness at `/health/ready`.
- Added deterministic real-Kafka proof of the shared-group failure mode, independent two-host fan-out, continued delivery after one host stops, and no replay after restart.
- Bounded per-connection subscription count and subscription-key length with validated defaults and hard ceilings.
- Added atomic subscription-batch rejection with `subscription_limit_exceeded` and `subscription_key_too_long` protocol errors.
- Selected .NET 10 LTS as the only V1 target and retargeted the library, tests, and .NET samples to `net10.0`.
- Added locked and audited dependency restores, warning/skip enforcement, Release builds, .NET and client tests, package retention, and real multi-host Kafka validation in GitHub Actions.
- Added MIT/package discovery metadata, SDK-provided Source Link, portable symbols, `.snupkg` generation, deterministic CI builds, and package validation.
- Added package-content inspection and a clean external ASP.NET Core consumer that verifies authenticated WebSocket delivery using only the packed package.
- Added low-cardinality .NET metrics for active state, routing outcomes, buffer pressure, subscription commands, and WebSocket send completion/failure.
- Removed raw authenticated user IDs from core and sample operational logs and completed the focused V1 security/reliability review.
- Added an outgoing queue-depth gauge plus a repeatable fan-out load harness covering scale, slow clients, churn/resubscription, source interruption, restart, and graceful shutdown.
- Recorded a passing four-server V1 operating envelope and sustained soak without making a universal throughput claim.
- Added the sequential cumulative V1 release-agent workflow and release checklist.

## [1.0.0-rc.1] - 2026-09-09

### Added

- Provider-neutral .NET 8 WebSocket notification library
- Authenticated ASP.NET Core endpoint with application user resolution
- Direct-user routing and opaque application-defined subscription routing
- Application-controlled subscription authorization and programmatic management
- Bounded connection buffers with three slow-client policies
- Single send/receive loops, heartbeat, compression option, and size limits
- Neutral message-source abstraction and direct publishing hub
- KafkaHighThroughput hosted consumer and multi-endpoint producer Web API samples
- Swagger UI and an OpenAPI document for all producer notification endpoints
- Reconnecting/resubscribing Next.js 16 client and sample UI
- Next.js clients organized under `samples/clients`
- Unit, integration, protocol, concurrency, sample, and live Kafka E2E validation
- Explicit `users` and `subscriptions` request fields on the corresponding producer endpoints

### Behavior

- Direct notifications reach all current connections for a user.
- Multiple route matches are deduplicated per connection.
- Notifications expire at the inclusive UTC `ExpiresAt` boundary.
- Per-connection accepted ordering is preserved by one FIFO sender.
- Source callback completion represents bounded local routing acceptance; successful connection delivery means WebSocket send completion.
- Local Kafka readiness waits for the consumer-group coordinator before starting the samples.

### Known limitations

- Single WebSocket server with in-memory state
- No replay, durable offline store, distributed backplane, built-in acknowledgement, WebSocket retry, deduplication, or exactly-once guarantee
- JSON text only; tenant scopes, binary protocol, subscription TTL, and multi-region routing are deferred
