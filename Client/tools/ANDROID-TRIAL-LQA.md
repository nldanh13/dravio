# Android trial build and P1 LQA (candidate)

Scope: Client/Assets/_Project, Client/DotnetTests, Client/tools. No Backend, Client/Integration, GameData, or committed ProjectSettings edits. Chặng 1–3 runtime gates remain unresolved; this is not a production release.

## Android build

Use Unity 6000.6.10f1 with Android Build Support, SDK/NDK and OpenJDK installed. Switch active target to Android. Run **Dravio / Build / Android trial ARM64 (release)** and choose an absolute APK output outside Client. Or use Unity batch mode:

```sh
Unity -batchmode -quit -projectPath /absolute/path/dravio/Client -buildTarget Android -executeMethod Dravio.Editor.AndroidTrialBuild.Batch -dravioAndroidOutput /absolute/path/Dravio-trial.apk -logFile /absolute/path/android-build.log
```

If no enabled build scene exists, prepare Boot with **Dravio / Setup / Create and register boot scene** before a fresh batch build. Interactive setup asks to save an Untitled scene and stops cleanly on Cancel. Batch mode reuses an existing Boot or creates one only when the loaded scenes already have saved paths; an Untitled scene causes an actionable preparation error without a dialog or discarded edits. See [the Setup regression checks](../README.md) for the Save/Cancel and existing-scene cases.

The explicit command temporarily sets IL2CPP, ARM64 only, landscape-only autorotation and non-development build; restores settings in finally (a killed Editor may require manual restoration). The Android preprocess guard rejects incompatible settings and known fixture artifacts. Runtime uses Screen.safeArea converted to IMGUI coordinates; old UI already has SafeAreaFitter. The entire DevOverlay is Editor-only; player WorldCatalog.PreviewEnabled / Skin.ShowSlotNames cannot be enabled. Editor demo no longer turns world preview on automatically. Other player platforms block; CommandBus rejects demo and local fixture transports in players. Android still has no approved backend profile, so the APK will show a blocked connection, not a playable P1 game. Do not add fixture/descriptor to Assets. Static source/asset checks cannot certify APK contents or secret absence.

## Localization

Read-only exact comparison with GameData/localization/ui-copy-and-errors-vi-en-v1.json. Its status is draft_native_lqa_required, production_allowed=false. lqa-key-inventory.json lists every registered key in mutually exclusive categories: 78 exact pack matches (still need native LQA), 946 client-only drafts, zero different-from-pack; 220 pack keys not registered. The merged island, diagnostic and local P1 copy remains draft. No change to GameData. See P1-LQA-CHECKLIST.md for remaining review.
```sh
node Client/tools/check-localization-lqa.mjs --report
```
Reports literal Loc.Get/Format missing sites and dynamic sites requiring review, checks all registered VI/EN placeholders and duplicates. Static audit is not exhaustive resolution of dynamic keys or hard-coded IMGUI strings. Draft inventory is audit metadata, not runtime content. No claim of bilingual completeness. 

## IL2CPP stripping and mobile network (device only)

The Editor runs Mono and never strips code, so these only show on a device build. `Client/Assets/_Project/link.xml` keeps `Dravio.Core` and `Dravio.Domain` whole (state, receipts, island codec, JsonUtility DTOs); `check-android-isolation.mjs` fails if it is removed. On every trial APK:

- Cold start, restore a saved island, open settings (JsonUtility) and replay one battle. Any `MissingMethodException`, `TypeLoadException` or empty settings after restart is a stripping regression: add the type to `link.xml`, do not lower the stripping level.
- Once an Android backend profile exists: play 10 minutes on real 4G/5G with Wi-Fi off, leave the island idle for 2 minutes, then lock the screen for 1 minute and resume. Expected: no silent disconnect while idle (server ping 25 s, idle island push 20 s, client watchdog 35 s), the session resumes from its last receipt after the lock, and the phone does not warm up while idle.
- Android transport rule: close both sockets on `Backgrounded` and reconnect on `Resumed` (CLIENT_ARCHITECTURE §7.4). Do not keep a socket or heartbeat alive in the background.

## Unity Test Runner

Windows: use [run-unity-validation.ps1 and the log protocol](UNITY-WINDOWS-VALIDATION.md) to run EditMode, startup smoke and LQA sequentially and collect their separate XML/logs outside the repository. The manifest keeps automated mock/demo results separate from manual HTTP and device evidence.

PlayMode: AuthoritativeStartupSmokeTests exercises boot -> session.bootstrap -> all 11 tutorial calls -> PvE navigation, blocked offline bootstrap and safe area geometry. Contract-shaped mock at validated checkpoint boundary, not actual HTTP, backend or strict raw wire verification. Founder stays baby; no fake growth/rewards. Legacy full-screen UI still demo-only. P1_text_overflow_matrix_vi_en_100_to_200 in UiShellTests (category LQA) measures actual Unity Text preferred size and button touch area across named demo routes in VI/EN at 100/125/150/175/200%; prints every issue and fails on findings. Dev overflow probe also runs all eight combinations (the PlayMode matrix additionally covers 175%) for current view. Run at representative landscape resolutions/aspect ratios including cutouts. Matrix covers representative route states, not every modal, tutorial substep, dynamic string, font/device or battle result. Real render and native LQA required; static audit cannot certify absence of overflow. 
```sh
Unity -batchmode -projectPath /absolute/path/dravio/Client -runTests -testPlatform PlayMode -testFilter Dravio.Tests.AuthoritativeStartupSmokeTests -testResults /absolute/path/startup-results.xml -logFile /absolute/path/startup.log
Unity -batchmode -projectPath /absolute/path/dravio/Client -runTests -testPlatform PlayMode -testCategory LQA -testResults /absolute/path/lqa-results.xml -logFile /absolute/path/lqa.log
```
Run these in separate Unity processes; do not use -quit with -runTests. Run interactive device/simulator LQA as well. 

## Required CI

```sh
(cd Client/DotnetTests && dotnet test)
node Client/tools/check-unity6-compat.mjs
node Client/tools/check-skins.mjs
node GameData/check-all.mjs
```

Dotnet test additionally runs the static Android and localization audits. CI does not execute Unity, IL2CPP, Android APK inspection, native LQA, or PlayMode. Record actual build/test logs and findings separately before release approval.
