# VS1 C# integration harness (local, candidate)

> Since 2026-12-23 the game client is Godot 4 ([ADR 0014](../../../Docs/adr/0014-client-godot-4-standard.md)). This harness stays as the C# test client of the disposable VS1/VS2 backend and compiles `Backend/Shared/Core/Network`. Passages below about Unity, the Editor Canvas, `LocalHatchBridgeTests` or `AuthoritativeCanvasTests` record the retired client, which is kept on the `archive/unity-client` branch.

## Current verification and local P1 scope

Tutorial/Auth/HTTP/PostgreSQL/.NET integration is implemented and the historical “not yet executed” notes below do not describe the latest recorded baseline. PR #240 head `672fa8a80f254d33ee4c689d1f8be61bd9b2ddf5`, merge checkout `6609ec303d50980ff705d08adb72a95670d40b9e`, has raw tutorial/editor bridge and P1 inventory results in [Backend evidence](../EVIDENCE.md). Device keystores, IL2CPP and real Unity/Android execution remain separate evidence.

`SliceCodec` keeps its ordinary tutorial/read allowlist by default. An explicit `allowLocalP1: true` instance accepts the already generated `building.create`, `building.upgrade`, `quest.claim` and `dragon.feed` shapes for the scoped local post-tutorial adapter; collect already shares the tutorial endpoint and the server checks progression. This option does not enable inventory, battle, feed-all or companion actions.

The disposable Editor descriptor can additionally advertise `collect_all: true`, `pve_engine: "ENGINE_V1"` and `supports_hatch: true` independently. Only the last field enables `allowHatch` alongside local P1. After the tutorial, `egg.hatch_preview` reads the selected egg's offer without reserving a command ID. A free eligible offer binds `egg.hatch_start` to the same checkpoint, egg, slot and preview ID. The client checks `egg.hatch_claim` against the selected job and a verified server clock. Both mutations share one pending store with the tutorial, harvest and battle. An interrupted request retains its original identity for explicit recovery even if a new read already contains the job or newborn.

The Editor Canvas submits selections through `CommandBus` and `LocalP1Command`. The HUD displays assets from verified reads. Hatch receipts identify the job or the newborn and its active or preserved destination. `LocalHatchBridgeTests.cs` exercises checkpoint matching, false capabilities, recovery and both destinations. `AuthoritativeCanvasTests` covers the control-to-transport boundary with scripted frames. Real Windows/HTTP verification follows the [local UI playtest](https://github.com/nldanh13/wingstolight/blob/archive/unity-client/Client/tools/AUTHORITATIVE-LOCAL-PLAYTEST.md). Android admission is unchanged.

Inventory integration tests use a separate internal constructor with the existing `design_candidate_not_runtime` P1 schema. Closed three-slot gear tuples are validated with draft 2020-12 `prefixItems`/`items:false`; ordinary codec methods remain closed for those actions. `P1FixtureProbe` covers actual local HTTP skill learn/upgrade/equip, craft preview/commit, enhance preview/commit, expired earned mail claim, exact/late replay, stale preview revision/epoch, takeover and authoritative wallet/skill deltas. Node separately checks items, gear and ledger/claim state because a full bag projection is still absent.

```sh
dotnet build Backend/vs1/Integration/TutorialE2E/TutorialE2E.csproj --configuration Release
export WINGS_E2E_DLL="$PWD/Backend/vs1/Integration/TutorialE2E/bin/Release/net8.0/TutorialE2E.dll"
bash Backend/vs1/run-local.sh --p1-e2e
```

The ordinary Lv2 founder must reject gear equip. The historical PR #240 [P1 inventory job](https://github.com/nldanh13/wingstolight/actions/runs/48900205827/job/150388998570) used a separate synthetic level/XP phase within its disposable account for positive equip/unequip and then restored its constraint; its ordinary phase recorded 6 commits, 5 rejections and 22 exact retries, and its seeded gear phase recorded 2 commits, 2 rejections and 8 exact retries. With migration 014, the current positive gear probe instead supplies explicitly synthetic, ledger-backed food to its isolated account and uses the manual-feed transaction to reach the required level; it does not bypass the history guard. Its C# output identifies this phase with `gear_fixture`; Node reports the synthetic food input and verifies the manual-feed journal. That injected-food scenario remains separate from the ordinary-account care scenario below. Full bag projection, Unity and production are separate acceptance work.

## Manual care after tutorial

The local adapter exposes the named `FeedDragon` command after tutorial completion. A selection retains its UID/epoch/config/revision/as-of checkpoint, dragon ID and exact food quantity. Known missing food or stale selections are blocked before dispatch; the server verifies ownership, history, supported XP range and actual availability under its UID lock. The immutable terminal feed result is published only after a coherent read and pending reconciliation. UI uses server-read level and satiety; the receipt can report the food spent and XP granted, but it is not used to reconstruct assets or a total-XP bar.

This is the bounded migration-014 manual DRG_001 history described in [backend scope](../README.md). It preserves the one-time tutorial feed receipt, catalog values and fixture enrollment. It does not enable auto-feed, arbitrary activity/preserved histories or the unresolved individual potential cap.

```sh
dotnet build Backend/vs1/Integration/TutorialE2E/TutorialE2E.csproj --configuration Release
export WINGS_E2E_DLL="$PWD/Backend/vs1/Integration/TutorialE2E/bin/Release/net8.0/TutorialE2E.dll"
bash Backend/vs1/run-local.sh --care-e2e
```

The existing `--p1-e2e` run also executes this care scenario after the separate inventory probes on the same disposable stack with a new account. `orchestrate-care.mjs` provisions only the ordinary tutorial account and opening wallet. The C# `--care-fixture` mode completes tutorial, harvests food, exercises the existing build/quest path, and feeds the resolver-derived amount needed for the next level. No extra food, direct XP/level update or backdated birth is supplied to that account.

The scenario deliberately terminates a feed transport child after the server commit, performs verified login and explicit takeover, reconstructs the encrypted pending command, and checks the original receipt after retry. It separately covers payload conflict, insufficient food, unowned dragon and a saved-but-never-sent request made stale by a real read; a durable `VERSION_MISMATCH` must let that pending command reconcile. The original TUT010 receipt must still replay unchanged. Node independently checks journal/debit counts, stored XP/level and wallet/ledger consistency.

`manual-care-expectations.json` is generated during the test build from the manifest resolver. It is test input only, not a runtime rule file. Execution results and tested SHAs belong in [Backend evidence](../EVIDENCE.md); a successful build alone does not prove these scenarios passed. The parent retains an ephemeral key and ciphertext test store, so process-probe evidence does not establish Windows DPAPI, whole-app durable storage, Unity or Android behavior.

## Session and recovery architecture

SessionBarrier is an engine-independent main-thread state machine in WingsToLight.Core.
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

Run: dotnet run --project Backend/vs1/Integration/SessionBarrier.Tests/SessionBarrier.Tests.csproj

The in-memory test store is only a test double. Production must use platform secure storage,
never PlayerPrefs or raw JSON. No Unity runtime compilation is claimed by .NET CI.

## Slice wire + HTTP candidate

`SliceWire` uses System.Text.Json and the existing generated local-only schema, rejects duplicate decoded keys, invalid UTF-8/strings, unsafe/nonintegral numbers, unknown fields, invalid enums and unapproved endpoints. `ReadCheckpoint` checks UID/epoch/config, revisions, absolute wallet, roster counts, tutorial prefix, entity uniqueness, removal overlap and cumulative snapshot schema; returns a new immutable state only after success. `LocalSliceHttp` permits only exact IPv4 loopback, no redirects/proxy/cookies, bounded request/response and deadlines; transport failures are not terminal receipts. Pending payload is validated before start and reconstructed with current transport epoch only. Caller still owns verified auth, generation/attempt fences, secure storage and atomic main-thread application. .NET 8 fixture lives outside Unity Assets intentionally; no STJ package/AOT integration or actual Unity runtime proof. Tests use a real ephemeral TCP HTTP listener, not the backend fixture (cross-language backend E2E still needed). Run `dotnet run --project Backend/vs1/Integration/SliceWire.Tests/SliceWire.Tests.csproj`.

## Cross-language tutorial E2E candidate

`TutorialE2E` exercises the actual tested backend commit `0248e89c962e054d8454487ab996561ae792c191` (PR #112) without merging/editing it. CI makes a separate pinned checkout, builds .NET 8, archives that commit into a disposable temp directory and adds only an integration hook to its runner copy. No hosted project or grants. Node provisions a synthetic account; C# performs both password logins itself and verifies UID via local Auth /user. Synthetic credentials passed privately over stdin, not JWTs. C# verifies all eleven steps, exact receipts, absolute snapshot/delta, unknown feed acknowledgement followed by explicit takeover, reconstructed barrier and exact retry; old session must be denied. Node reconciles actual ledger, one farm/dragon, one committed feed. The unknown acknowledgement is deliberately discarded after server commit, not a real network fault or device restart. Test store is in-memory; Unity, secure storage, provider/production acceptance remain blocked. CI reruns of prior head failed before job logs were retrievable (GitHub BlobNotFound); no code failure diagnosed. Do not assert this new test passed until logs exist. Backend baseline remains 165 pgTAP + Node HTTP tutorial verified. No backend schema or pinned catalog edits.

## Encrypted pending envelope (local .NET candidate)

`EncryptedPendingStore` implements `IPendingCommandStore` using AES-256-GCM, fresh 96-bit random nonce, 128-bit tag, versioned bounded binary framing, and verified canonical UID as associated data. Exact raw payload, request ID, endpoint, config and expected revision are encrypted; no JWT/session epoch. Revalidates the existing schema on load/save; transient key/plaintext buffers are cleared. The caller must supply `IAccountPendingKey` (existing account-bound key, no silent replacement) and `IAtomicPendingBlobStore` (durable atomic create-if-absent, compare-delete, genuine absence only). No actual platform key vault or durable filesystem implementation is provided, and AEAD does not prevent rollback of an entire previously valid ciphertext by a compromised storage layer. Test doubles exercise tampering, cross-UID substitution even with identical key, truncation, lost key, duplicate create, wrong receipt deletion, exact retry after new binding, storage failure and fresh nonce. They do not prove process/device persistence. No PlayerPrefs or plaintext fallback. Outside Unity Assets pending STJ/AES-GCM IL2CPP and secure storage integration. New CI required; prior jobs failed without logs; local environment lacks dotnet/Docker. No production or spec changes.

## Shared wire conformance and CI blocker (2026-12-09)

Independent local Node 22.16.0 verification used the exact PR #112 mutation decoder blob `dd0a0a5d734cafe02b4a6e2cb79ea850e803910f` and existing mutation test blob `cb175a744e4ad5e4a8566c1c0489698271da7074`: 4/4 original test groups passed. New `Conformance/wire-oracle.mjs` passed 32 raw vectors, 6 request vectors and 4096 seeded BigInt exact-integer oracle cases (19 accepted, 4077 rejected). Run `node Backend/vs1/Integration/Conformance/wire-oracle.mjs /path/to/verified-backend-checkout`; the script verifies source Git blob SHA before import. C# tests now consume the same 38 vectors; adjust maximum parser container depth to 65 with explicit value depth <=64, and require whole-string anchored regex match (JS UUID final-LF rejected). .NET changes are not yet verified. No SDK or Docker in current sandbox; SDK download DNS unavailable. GitHub latest ten main runs and client runs fail in 2–4s, with null steps and missing log blobs; no confirmed cause, no additional blind reruns. Backend 0248e89 evidence remains valid; no merge or deployment. Do not treat this Node oracle as C# or Unity evidence.

## Run C# directly against the foreground Editor bridge (#167)

This is a .NET 8 integration harness, not Unity runtime. No new UI, production provider or package. With #167 checked out separately and its disposable bridge running (`bash Backend/vs1/run-local.sh --serve`), run from the #114 checkout, replacing the input path with the private descriptor printed by that runner:

```sh
dotnet build Backend/vs1/Integration/TutorialE2E/TutorialE2E.csproj --configuration Release
dotnet Backend/vs1/Integration/TutorialE2E/bin/Release/net8.0/TutorialE2E.dll --editor-bridge < /path/to/editor-connection.json
```

Use a fresh disposable account each time. This command consumes all eleven tutorial steps and changes the fixture state; it is not an account-reset tool. Stop/restart the disposable runner to reset. Only local Auth and exact IPv4 loopback game HTTP; synthetic email addresses, public Auth key only, no redirects/proxies/cookies, bounded input and response, redacted errors. C# logs in through password grant, resolves UID through /user, then uses existing game bootstrap and explicit takeover. No raw JWTs passed to the harness; no refresh or platform secure token storage. In Editor mode initial wallet baseline is read from revision-zero snapshot, not independently queried from DB; the automated pinned E2E still reconciles the ledger separately. The descriptor is sensitive test credentials, never copy into Assets or send in chat. Do not run against hosted or real user accounts. New C# code and tests authored but not built or executed here (no .NET SDK or Docker); do not merge until real test results. No Unity/device or production acceptance.

## Reconnect revision floor

Same-UID verified rebind retains the last accepted account revision, including explicit epoch changes. After restart or sign-out, a loaded pending command establishes a minimum revision from its original expected revision. Stale snapshots cannot unlock mutation retries; other UIDs remain independent. This is not a persistent high-watermark for accounts without a pending command, nor a substitute for validating/authenticating the read before applying it. Regression tests cover refresh, takeover, process reconstruction, syncing and UID isolation. CI required; no Unity runtime or production claim.

## Encrypted tutorial recovery E2E

The local C# tutorial harness now uses the existing AES-GCM EncryptedPendingStore for all eleven commands, with ephemeral account-bound key and ciphertext-only blob test doubles. After the feed acknowledgement is deliberately discarded and a second login explicitly takes over, corrupted ciphertext and unavailable key must block dispatch. Restoring the test ciphertext/key and reconstructing the store and barrier must recover the original command (not the same object), receive the same durable server receipt and delete the blob only after a coherent read. The existing database reconciliation remains unchanged. This does not provide platform storage, durable filesystem, process restart or Unity/Android evidence. CI required.

## Abrupt .NET process recovery probe

PendingStorage.Tests now launches a separate .NET child, persists an AES-GCM envelope before dispatch, then terminates that child after its save checkpoint. A new child reconstructs the exact command from a temporary ciphertext file using an ephemeral parent-owned key supplied via stdin. It rejects a stale revision, retries with the original identity and reconciles a synthetic terminal receipt only after a ready read. The sequential disk fixture is test-only: no concurrent writer, atomic rename, directory fsync, power-loss, Android/iOS keystore, or real backend settlement in this probe. Actual local backend settlement remains covered separately by TutorialE2E. CI required.

## Feed transport process interruption E2E

In CI the real local feed mutation runs in a separate .NET transport child that reconstructs the AES-GCM command using the authenticated parent fixture's ephemeral key and binding. The child emits the real receipt only through a private stdout pipe and is terminated before reconciliation. After explicit takeover, a fresh child reconstructs the same ciphertext and sends the exact feed request again. The parent compares the receipts, applies a coherent read and the existing database reconciliation still requires one committed feed and the expected food balance. Editor mode retains direct transport. No whole-app process restart, durable storage, device keystore or production/Unity claim: parent retains auth, key, ciphertext and previous read in memory. No credentials in arguments or files. CI required.

## Typed local tutorial read view

`SliceWire/TutorialReadView.cs` projects a validated `ReadCheckpoint` into immutable typed UI-facing data: absolute wallet and reservations, HQ/buildings, active dragons with exact milli-stats and skill IDs, eggs, jobs with server timestamps, quests, roster totals and tutorial state. No mutation permission, local time simulation, hidden genetics, reward calculation or new wire fields. Collections are read-only copies; missing resources are not invented. The local E2E consumes this view for food, progress, hatch job, founder, farm and final tutorial assertions. It is a .NET integration candidate outside Unity Assets, not an actual Unity adapter; platform/AOT and visual testing remain required.

## Local client session coordinator

`TutorialClientSession` combines the existing session barrier, strict wire codec and typed view on a single caller-owned thread. The caller still verifies auth/binding and transport/terminal provenance. Read tickets are single-use, supersede older callbacks within the same generation, carry immutable requests, and block new actions until accepted. Invalid or failed current reads invalidate transport without replacing the last view; `IsSynchronized` and `CanStart` distinguish stale display from mutation permission. Sign-out clears account display and same-UID rebind requires a coherent full read when epoch/config changes. Local TutorialE2E now consumes this coordinator. No Unity runtime, async scheduler, secure platform storage or production activation; CI required.

## Local tutorial transport driver

`LocalTutorialTransport` links a caller-installed verified login/epoch to the session coordinator and existing loopback HTTP. Refresh, submit and explicit pending retry are single-flight per driver, return classified outcomes, and never queue writes offline or automatically retry. Network errors/cancellation after dispatch retain pending identity and require a new read; stale callbacks cannot publish another account's state. The caller must serialize lifecycle and state operations on its synchronization context, independently verify bootstrap/takeover, and replace the driver on binding change. The normal local TutorialE2E steps use the driver; the special feed interruption probe remains explicit test instrumentation. No Unity runtime, device secure storage or production transport. CI required.
