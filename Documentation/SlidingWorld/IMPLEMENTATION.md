# Sliding World — implementation notes

## Open it

Open `Assets/Scenes/SampleScene.unity` in Unity 6000.1.17f1. The saved **World** button sits underneath Play. The normal victory popup also offers World with the completed-level count and pending rewards.

## Editing the layout

1. In Edit Mode select **Sliding World** in the scene Hierarchy. The root starts inactive to leave the main menu visible. Its **World Meta Layout** inspector has preview buttons for the map and each island.
2. Expand `Safe Area → World Panel → Content`. Choose **World Map** for the six cards or select an island. Use **Claim**, **Slide**, **Final tile** or **Complete** to show the corresponding controls without playing levels. These buttons change object visibility using Unity Undo. They do not change player progress.
3. Move or resize the numbered **Slot** RectTransforms under **Tile board** to change where pieces land. Edit a child **Tile** to change that piece's artwork or offset. Slot order and tile ID order are serialized in World Island View. Keep those references intact. The extra Empty slot object swaps with the ninth piece during play.
4. Select the root and click **Hide World**, then save the scene. Scene changes are prefab overrides. To change the shared layout, open the prefab directly or apply the desired overrides. Play Mode restores visibility, progress text, puzzle arrangement and button availability from the save. The safe area and panel scale are automatic unless you disable **Fit To Safe Area**.

The root prefab is `Assets/Resources/WorldMeta/SlidingWorld.prefab`. The six island prefabs and two entry buttons live in `Assets/Prefabs/SlidingWorld/`. Search the scene for **World Entry** and **World Win Entry** to edit the two buttons. Confetti and fireworks are temporary gameplay effects.

The world is a separate overlay: Back returns from an island to the map, then closes the overlay. Play Puzzle resumes the first unlocked uncompleted normal entry, or opens mode selection when all entries are completed.

## Implemented

- Six islands across the existing 4 × 30 normal entries; no new normal levels.
- Six milestones per island at local completions 1, 3, 6, 10, 15 and 20.
- Durable, banked rewards; two slide-connection tasks per island; upgrades and a ninth-tile capstone.
- Stars from existing saves backfill unique completion credits. Replay and star improvements do not add credits; challenge wins use their separate existing path.
- Illustrated 2.5D atlas art for Quiet Lake, Village, Orchard, Windmill, Lantern Woods and Festival.
- Tap/swipe tile moves, free bounded-search hints, one-step undo and task reset. Final tile supports drag/drop and tap-select/tap-slot.
- Lake restored variant and river overlay, island celebrations, Festival fireworks, effects preference, existing audio preferences.
- Additive serialized meta data in `GameSaveData`. Existing mode arrays, currencies and account/guest behavior are retained.
- Cloud restore waits while the world is open; old baselines are normalized before conflict comparison.
- Saved UI respects safe area and scales to the available screen. Most shared UI labels use the existing translation catalogs. Island and project names currently fall back to English.

## Design boundaries

The six islands use a shared connection mechanic: a source east port, a straight channel with west/east ports, and a destination west port. Authored starts differ in move depth. This is not a general branching pipe network or a simulation of wind/power. The rules explicitly enforce the three-tile connection.

Artwork is generated illustrated terrain, not 3D geometry. Characters and structures in atlas artwork are static; glow, water overlay, confetti and fireworks supply animation. Production art polish can replace atlas textures without changing progression logic.

WorldMeta PNGs must use **Default / 2D** texture import settings. Cubemap import makes `Resources.Load<Texture2D>` return null and produces blank white/grey UI tiles. All six metadata files now explicitly use 2D; the importer enforces `TextureImporterShape.Texture2D` and has a version bump to invalidate stale imports. The first isolated test copy had 2D settings while the working project's metadata had Cubemap settings; that difference caused the original visual check to miss this issue.

The source of truth is the existing 120 normal completion records. Meta progress never unlocks or blocks normal puzzle levels. Visual task layouts may rearrange when starting a new project; already earned upgrades remain saved.

## Main files

- `Assets/Scripts/Meta/WorldMetaRules.cs`: island definitions, milestone thresholds, normalization, claims, moves, hints.
- `Assets/Scripts/Meta/WorldMetaUI.cs`: map, island UI, transaction integration and navigation.
- `Assets/Scripts/Meta/WorldTileInput.cs`: drag input and capstone drop.
- `Assets/Scripts/Meta/WorldCelebration.cs`: bounded visual effects.
- `Assets/Scripts/Data/GameData.cs`: additive save classes.
- `Assets/Resources/WorldMeta/`: six texture atlases; imported by `WorldMetaAssetImport`.

Integration hooks are in MainMenuUI, WinPopupUI, GameManager, UIManager, BackButtonHandler, SaveManager and CloudSaveSync. Existing uncommitted work in these files was preserved.

## Validation

Run:

```powershell
dotnet run --project Tests/WorldMeta/WorldMeta.Tests.csproj
dotnet run --project Tests/Economy/Economy.Tests.csproj
dotnet run --project Tests/Localization/Localization.Tests.csproj
dotnet run --project Tests/CloudSave/CloudSave.Tests.csproj
```

WorldMeta tests cover all 121 completion-count states (0–120), exact reward boundaries, all 12 connection tasks, migration, duplicate claims, undo, invalid layouts and capstones. Cloud tests use in-memory adapters, not live Firebase.

Verified checks: **5,626 world-meta**, **269 economy/collection**, **2,500 challenge rules**, **60 localization**, and **36 account/cloud** checks passed. Unity runtime and editor assemblies compile successfully.

`WorldMetaValidation.Run` is a batch integration entry point restricted to a separate copy whose product name contains `WorldMetaValidation`. It exercises normal-win credit, replay deduplication, main-menu/victory entry buttons, art loading, all six island views, Unity JSON backfill, a real coroutine-driven river slide, final placement and cloud JSON restore. With graphics enabled, it also captures the map, Quiet Lake task and Festival completion at 1080 × 1920. Runtime errors fail validation. Never point this test at player preferences.

The previously missing Challenge result-popup references have been repaired in SampleScene. Its authored prefab is retained, the dynamic button labels are visible, and duplicate Continue events cannot skip a Marathon round. See `Documentation/ChallengePopupFix.md` for flow validation.

Android device frame rate, touch ergonomics and live Firebase sync still need device QA; compiler and desktop/headless tests do not establish those results. No APK/AAB has been published.
