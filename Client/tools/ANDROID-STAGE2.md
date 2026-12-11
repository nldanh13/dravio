# Chặng 2 — Android / pending / P1 (candidate, not runtime acceptance)

Scope: Client/Assets/_Project, Client/DotnetTests, Client/tools only. CURRENT §2–4, Backend/vs2/CLIENT_HANDOFF.md, generated vertical-slice-v1, and manifest-resolved screen_actions remain authoritative. No feature flags or server endpoints were changed.

## Secure pending

SessionBarrier was already under Core/Network; reuse its verified binding, one-pending, revision floor and terminal-read reconciliation. New EncryptedPendingStore uses the DPC1 framing and account-bound AAD of Integration/PendingStorage/EncryptedPendingStore.cs (read-only reference). IPendingPayloadValidator must validate exact endpoint payload with approved raw codec; no JSON files, JWTs, epoch or raw key are persisted. Store requires existing key even for an empty slot. The key interface encrypts/decrypts without exporting a key. Platform blob interface requires durable CAS, no fallback. Wipe transient plaintext buffers where controllable.

Android candidate: AndroidKeystorePendingVault (JNI) and DravioPendingVault.java use AndroidKeyStore AES-256/GCM with provider-generated nonce and 128-bit tag; namespace by approved API/Auth origins and verified UID. A durable enrollment marker prevents silent regeneration after key loss. Explicit enrollment only after verified Auth binding. Blob resides in getNoBackupFilesDir; per-account process/file lock, temporary file + atomic rename under account lock (Stage 3), fsync file and directory, compare-delete; errors block writes. No software-key or ordinary file fallback. Rename/fsync support, Java plugin import, JNI byte arrays, R8 retention, Keystore invalidation and process death require actual Android build/device evidence. If unsupported, fail closed. Do not enable minification until JNI class retention is verified. Existing Windows DPAPI pending records from Chặng 1 are unchanged, not migrated or deleted; no claim they use AES-GCM.

## Android transport

AndroidBuildTransport has no approved origins or provider and defaults to blocked, not FakeServer. Its distinct configuration accepts only non-local HTTPS DNS origins and no userinfo/query/path; syntactic checks are not proof of approved hosting or DNS security. Provider must be reviewed for TLS/redirects, Auth verification and strict codec, SessionBarrier + vault usage. No Editor descriptor, environment lookup or adapter DLL in Android path. Build guard rejects known local fixtures and descriptor-shaped JSON in Assets; static scan is not an APK secret audit.

## Action integration

generate-p1-action-routes.mjs reads only the manifest-resolved screen_actions and slice schema and projects 158 actions, including 66 P1, 13 P1 endpoint matches. No authority inferred from a DTO. Existing local fixture allows only session + tutorial. TUT_009 UI_building_collect is the sole matched P1 mutation executable against that fixture; router binds exact starter farm from verified snapshot and rejects wrong target or not-ready session. Other matched P1 mutations/preview (feed, feed_all, collect_all, create, upgrade, hatch preview/start/claim, cancel_job, item.use, battle.resolve, quest.claim) display runtime-unavailable reasons until approved backend; see Stage 3 battle candidate; 21 P1 network actions lack wire contract. Local navigation is not a server call. P2–P4 remain locked. Skill template wire DTOs lack approved screen actions and remain blocked. Restricted Editor Play Mode exposes per-screen action status, not full island HUD hookup. No new endpoint or DTO field invented.

## Evidence / commands

Run from repository root: 
```sh
(cd Client/DotnetTests && dotnet test)
node Client/tools/check-unity6-compat.mjs
node Client/tools/check-skins.mjs
node GameData/check-all.mjs
node Client/tools/generate-p1-action-routes.mjs
node Client/tools/check-android-isolation.mjs
```

The Core AES-GCM framing tests use .NET 8 BCL cryptography and a synthetic CAS/key provider, not Android Keystore. The netstandard2.1 Editor adapter source-links Core to check compatibility. Actual Unity compilation, IL2CPP Android export/APK inspection, on-device provisioning/tampering/key invalidation/restart/concurrent writer/disk failure, and approved Auth/HTTPS/P1 runtime remain unverified. Chặng 1 Unity runtime acceptance is also still open. Do not call CI an Android or full P1 acceptance.
