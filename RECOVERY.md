# SLIDOO recovery

Recovery checkout: `C:/gAME PROJECT/SLIDOO-Recovery`
Branch: `codex/recovery`
GitHub baseline: `edad72e28c1a639c99648a430636625f381a9424` (3 December 2026).

The damaged original project and `C:/New folder` were left unchanged.

## Recovered

- Main game, fixed image progression, four difficulty modes, increasing puzzle complexity, line tap/swipe movement, drag swaps, undo and complete-image reveal.
- Persistent coin wallet, shop cosmetics with board/background tabs and cards, powerups, daily spin, collection progress, challenge modes, daily/weekly rewards and streak milestones.
- Google/Firebase login, separate guest/account saves, cloud-save conflict policy (device changes take priority), editable profile/name/six avatars, sign-out confirmation, achievements and Firebase leaderboard (top 15 plus own rank).
- Server-calendar reward protection, privacy-policy URL, gameplay HUD/layout logic, button feedback, sound effects, win confetti/music and next-level pulse.
- Editable scene setup tools, original Firebase SDK, native Android integrations and original artwork recovered from Downloads.
- Daily-spin coin image installed in the saved scene.

Sources were recovered from the GitHub backup, surviving 12 December runtime/editor assemblies, original local edit records and surviving assets. Some C# files were decompiled; behavior was recompiled and tested. Evidence and original assemblies are preserved locally in `RecoveryEvidence/` (excluded from Git).

## Validation

- Unity baseline and restored runtime/editor compilation passed.
- Saved scene: zero missing MonoBehaviour scripts.
- Play-mode smoke test: 18 screen/popup states, zero runtime errors; uses a separate test product to isolate PlayerPrefs.
- 3,844 difficulty checks, including 960 generated puzzles.
- 11,293 line-slide checks; 16 trusted-clock checks.
- 33 account/cloud-save checks (offline adapters).
- 62 leaderboard/achievement progression checks.
- 269 economy/collection and 2,500 challenge checks.
- Native Google login, cloud-save, leaderboard and optional Play Games Java sources compiled against local Android dependencies.

## Review still needed

The latest manually edited `SampleScene.unity` was not found. This scene starts from the GitHub version and reapplies recovered editable setup tools. Recent manual sprite assignments, positioning and other visual adjustments may differ and need phone/tablet review. No claim is made that the latest manual scene is an exact copy.

Device Google login/cloud sync must be tested again with the restored build. Existing Firebase Console data and published rules were not modified. Google Play Console integration remains optional/disabled, as before.

Open `Assets/Scenes/SampleScene.unity` in Unity 6000.1.17f1. Do not use the full scene-builder command over manual edits. The recovery setup utility is intended for restoration, not for resetting UI every time.

Android recovery build uses the original Firebase application ID and requires API 24 (Android 7.0) or newer to match Firebase Auth 25.0.0. The first build exposed the old API-23 setting; this was corrected. Cosmetic prices serialized in the baseline scene are migrated once to the agreed increased values. The avatar picker is refreshed when its restored image count changes.

## Final Android validation

`Builds/Slidoo-Recovery.apk` built successfully with zero build errors. File size: 144,593,024 bytes (144.6 MB / 137.9 MiB). This is a local debug-signed recovery test build, not a store release. The saved scene has six avatar references and zero missing scripts. Restored serialized prices: frames 5,000 / 10,000 / 15,000 (additional frames 15,000); backgrounds 7,500 / 15,000 (additional backgrounds 15,000).
