# Local integration bridge (candidate)

SessionBarrier is an engine-independent main-thread state machine in Dravio.Core.
It does not replace FakeServer, CommandBus or Bootstrap. The demo stays explicitly fake.
No new Unity package, API activation or production client.

- Read/ready before new mutations or retries. One unresolved command per active UID.
- Save immutable endpoint/request_id/config/expected_revision/payload BEFORE dispatch.
- Transport epoch is supplied separately after verified binding/explicit takeover.
- Unknown transport result invalidates local generation. No automatic new ID.
- Validated terminal receipt requires a fresh coherent read before pending deletion.
- Callback fencing by UID/generation/epoch and attempt, revision non-regression.
- Storage failures fail closed; IPendingCommandStore is a boundary, not a secure implementation.
- No client-side asset grant or receipt arithmetic. No provider, HTTP codec, raw response validator,
  actual encrypted Android/iOS store, Unity adapter, background lifecycle wiring or IL2CPP evidence.
- Adapter must verify response identity, serialize all operations on main thread, discard stale
  read callbacks before applying read model, use strict generated contract codec and explicit
  takeover. No pending is erased by switching UID or signing out. This local tutorial-only allowlist
  does not authorize general building.collect outside TUT009; backend remains authoritative.

Run: dotnet run --project Client/Integration/SessionBarrier.Tests/SessionBarrier.Tests.csproj

The in-memory test store is only a test double. Production must use platform secure storage,
never PlayerPrefs or raw JSON. No Unity runtime compilation is claimed by .NET CI.
