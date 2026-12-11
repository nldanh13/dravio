# Chặng 3 — secure pending / battle.resolve candidate

Scope: Client-owned paths only. CURRENT §2–4, Backend/vs2/CLIENT_HANDOFF.md, D23 BATTLE_TX_V1 and generated vertical-slice-v1 schema unchanged. No production activation.

## Storage

The Stage 2 Android-only JNI vault remains non-exportable AES-256-GCM (AndroidKeyStore). Publication uses same-directory temporary write, file fsync, atomic rename under the per-account process/file lock, directory fsync. Check absence inside the same lock; all writers must use this private vault, not direct file writes. Read also fsyncs the directory before reporting absence or a record to resolve ambiguous rename/unlink durability. Key marker is created before enrollment; missing key or corrupt record blocks rather than regenerating. No PlayerPrefs, plaintext, or fallback. No changes to Editor DPAPI.

## Battle scope

Only PVE_001–004; unique active idle juvenile/adult team, health >=40000 milli, 1–5 positions, valid explicit tactics and equipped skill order. Server decides admission, HQ, prior stage and settlement. Default SessionBarrier stays tutorial-only; battle provider opts into battle on the same single-pending barrier. AuthoritativeBattleTransport owns this barrier and vault; other mutations are disabled. IApprovedBattleWire is a boundary for a reviewed non-fixture HTTPS/Auth provider and strict raw decoder, NOT a supplied/deployed backend. Its verified read must materialize the exact snapshot/delta and its response projection must distinguish a durable terminal receipt from transient error. No direct RPC to private battle preparation/finalization, no new endpoint.

Persist immutable request ID/config/expected revision/payload before dispatch. Encode only schema fields, including the optional expected_revision captured at admission; use current verified epoch after explicit takeover. Backend must still approve canonical hash / optional expected_revision semantics before activation. Pending/busy: retain pending, wait retry_after_ms (D23 default 1s for BATTLE_BUSY), fresh verified read before exact retry. No fabricated active_battle_resume. After process restart only original pending is known; fresh read and exact retry recover status (previous poll delay is not persisted). Terminal committed/rejected only if authenticated and durable; BATTLE_ABORTED distinct from loss. REQUEST_CONFLICT / VERSION_MISMATCH / SESSION_REPLACED remain unresolved, fail closed. Keep ciphertext until ready snapshot at or beyond terminal revision; no wallet or reward arithmetic, no replay generation. Late callbacks retired by binding/attempt fence and operation generation on pause.

CommandBus exposes typed battle submission/retry only for IApprovedBattleCommandTransport, never local Editor fixture or demo. Android integration view offers PVE_001–004 and active roster positions/tactics, explicit takeover, server battle status and exact retry. The existing full PveScreen remains demo-only because it uses legacy IslandState/UiRoot. AndroidBuildTransport still has no approved origins/factory; no real connection or action enabled. A DTO is not runtime permission. The P1 matrix remains locked for unavailable endpoints. Backend handoff still lacks real battle engine/settlement and active battle resume summary; no field invented.

## Verification

Run (from repository root):

```sh
(cd Client/DotnetTests && dotnet test)
node Client/tools/check-unity6-compat.mjs
node Client/tools/check-skins.mjs
node GameData/check-all.mjs
```

Shared EditMode tests exercise gating, pending -> busy -> aborted, callback fences and recovery. .NET tests use real BCL AES-GCM, synthetic durable CAS and scripted wire responses validated with a test-only battle-scoped projection of the existing strict SliceCodec (generated into DotnetTests/obj; runtime Integration codec remains tutorial-only), verify exact request after restart, no receipt reward application, tampering/key loss. They do not exercise actual device persistence or live backend. Before acceptance: build Android IL2CPP, inspect APK/fixture exclusion, test JNI + Keystore, atomic rename/fsync on device, kill process at write/rename/receipt/read boundaries, corrupt ciphertext and invalidate key; approve backend provider, Android-compatible strict runtime codec and wire semantics, run real PVE_001–004 + explicit takeover and lost-response tests. Do not claim Unity/Android execution from CI.
