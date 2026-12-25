# SLIDOO — Sliding World implementation handoff

Build target: Unity 6000.1.17f1, existing SLIDOO project. This document is a proposed implementation specification, not a report of completed Unity work. The reference demos are browser prototypes only.

## 1. Product goal and approved visual direction

Keep SLIDOO's normal image sliding puzzles as the main game. Add a persistent 2.5D world that grows when the player completes normal levels. The player earns world rewards, performs short sliding connections, and sees permanent changes: water flowing, flowers blooming, bridges opening, lanterns lighting.

Target journey: **120 unique normal level completions, six islands, 20 completions per island**. Retain the existing four modes with 30 levels each; no level expansion is required. Each island uses a 3×3 board. While sliding, there are eight terrain tiles and one empty position. On island completion, the player places a ninth garden/landmark tile; the board becomes a fully filled, non-sliding display.

Visual direction: lush illustrated sprites, fixed elevated camera appearance, red roofs, rounded grass edges, visible terrain thickness, turquoise water, flowers, warm wooden UI. Use the attached Quiet Lake and Festival references. Do not substitute plain colored squares or emoji in the finished product. No actual 3D models are required.

Festival Island ends with a central golden-star plaza, cottage, market, orchard, windmill, lantern grove, lighthouse, music stage, and final flower arch. Placing the final tile starts an island-wide celebration. No empty cell remains in the finished island.

## 2. Verified project facts and fixed 120-level scope

These facts were inspected in the current checkout; recheck them before editing:

| File | Relevant existing behavior |
|---|---|
| `Assets/Scripts/Core/GameManager.cs` | `OnPuzzleSolved()` handles normal wins; challenge wins branch to `ChallengeRuntime.Complete()`. Updates stars, rewards, saves, then raises `OnLevelWon`. |
| `Assets/Scripts/Gameplay/LevelController.cs` | Loads images via `CollectionProgress.ImagePath(levelIndex)`. Its `HandleBoardSolved()` is empty; do not assume this is the authoritative reward hook. |
| `Assets/Scripts/Gameplay/BoardManager.cs` | Existing normal puzzle board; keep meta board input/state separate. |
| `Assets/Scripts/Data/GameData.cs` | Four modes, `LevelsPerMode = 30`, `ImagePoolSize = 30`, `ModeSave.levels = new LevelSave[30]`. |
| `Assets/Scripts/Data/CollectionProgress.cs` | Accepts indices 0–29 and resolves `Puzzles/puzzle_XX`. |
| `Assets/Scripts/Core/SaveManager.cs` | JSON/PlayerPrefs save, transaction helper, guest/account handling; cloud validation currently requires 30 levels per mode. |
| `Assets/Scripts/Core/CloudSaveSync.cs`, `CloudSavePolicy.cs` | Existing cloud synchronization and restore policy; preserve its behavior unless deliberately versioned. |
| `Assets/Scripts/UI/WinPopupUI.cs` | Existing next-level flow also includes a 30-level boundary. |
| `Assets/Scripts/Core/UIManager.cs` | Integrate navigation with existing screens. Inspect actual screen/popup lifecycle first. |
| `Assets/Scripts/UI/WinConfetti.cs`, `AudioManager.cs`, `SafeAreaHudAnchor.cs`, `LocalizedLabel.cs` | Inspect for reusable effects, sound settings, safe-area and localization patterns. |

**The approved target matches the existing 120 mode-level slots: four modes × 30 levels.** Preserve these counts, existing image assignments and level-unlock rules. Do not turn replay wins into fake new-level completions.

Level-catalog integration:

1. Inventory all existing `(mode, levelIndex)` entries and assign 120 stable IDs without changing their identities.
2. Retain `LevelsPerMode = 30`, existing save-array lengths and 30-image pool behavior. Different modes using the same image still have distinct completion IDs.
3. Validate that all 120 entries are reachable under existing unlock rules and resolve their current image assets.
4. Do not append levels, expand arrays to 35, or alter cloud level-count validation for this feature.
5. Save migration is only for adding/backfilling world-meta data. Existing normal level data remains structurally unchanged.

## 3. Counting progress: precise rules

- A completion credit is one previously uncompleted normal **mode-level entry**, identified by a stable catalog ID. Example: `normal.easy.001`. This counts a different difficulty entry separately even if it uses the same picture.
- Replaying the same entry, earning more stars, changing controls, or repeating the win callback gives no additional meta credit.
- Daily/challenge puzzles, rewarded ads and debug-unlocked levels give no credit in v1.
- Track a set/list of completed IDs. Derive the count; do not trust an increment-only integer.
- Displayed level ranges below describe the player's first, second, … unique normal completions. They do not require a particular mode order.
- A basic one-star completion qualifies; powerups do not invalidate meta rewards.
- Normal level access must never be blocked because a player skipped a world interaction.
- The small progression demo awards a river after one puzzle only to demonstrate the loop. Production pacing below awards it at completion 3.

## 4. Full 120-completion map

| Island ID | Completions | Theme | Connection focus | Final payoff |
|---|---|---|---|---|
| quiet_lake | 1–20 | Cottage and lake | Spring → river → lake | Garden capstone, boat departure |
| little_village | 21–40 | Houses and market | Paths between locations | Village square comes alive |
| orchard_valley | 41–60 | Fruit trees and fields | Irrigation channels | Harvest celebration |
| windmill_hills | 61–80 | Mills and flower fields | Wind/route links represented by clear ports | Windmill starts, fields brighten |
| lantern_woods | 81–100 | Forest and lanterns | Paths and light connections | Lanterns and fireflies |
| festival_island | 101–120 | Shared celebration, harbour and lighthouse | Paths into central plaza | Ninth garden tile triggers finale |

Moon Harbour is not a separate island in this scope. Its lighthouse, dock and boat become Festival Island locations, preserving the established final artwork. The world map contains exactly six nodes.

Each island's local reward milestones are **1, 3, 6, 10, 15, 20**. Global threshold = islandIndex × 20 + local milestone, where islandIndex starts at zero.

Six milestones do not mean six new grid cells. Rewards upgrade existing tiles, replace reserved terrain variants, unlock connection tasks, or supply the final ninth tile. Never exceed nine cells.

Next island becomes available when its first completion credit is reached (21, 41, etc.), independently of unfinished decorative tasks on older islands. Previous islands remain accessible. All rewards are banked if the player continues normal levels without visiting the world.

## 5. Quiet Lake: first production slice

| Local completion | Reward | Required world interaction | Persistent result |
|---|---|---|---|
| 1 | Cottage repair | One guided claim/restore tap | Lit cottage, first resident |
| 3 | River construction | Short slide goal | Lake fills, fish appear |
| 6 | Garden upgrade | Claim to upgrade existing land | Flowers and butterflies |
| 10 | Bridge project | Authored 2–3 move route goal | Bridge and dock become usable |
| 15 | Orchard/boat preparation | Claim upgrade | Fruit trees and boat at dock |
| 20 | Final flower-garden tile | Drag or tap placement | All nine cells filled; island celebration |

First river task uses row-major indices 0–8:

```text
Before:                         After one slide:
[Cottage][River ][Grove  ]       [Cottage][Empty  ][Grove  ]
[Spring ][Empty ][DryLake]       [Spring ][River  ][WetLake]
[Garden ][Bridge][Orchard]       [Garden ][Bridge][Orchard]
```

River moves from index 1 into index 4. Empty position moves to index 1. Connectivity requires spring east port → river west/east ports → lake west port. The win comes from valid matching connections, not simply moving any tile or matching a hardcoded screenshot.

Before the river is earned, its reserved location is ordinary land, not a second empty slot. Claiming the river reward replaces that land variant with the river tile in the authored task layout.

After this goal, lake restoration is permanent. Future tasks use an explicitly introduced authored arrangement; transition with a brief board reset/rearrangement animation. Completed locations keep restored visuals. Never quietly remove earned progress when a later task rearranges the board. A previously completed project is no longer reevaluated for reward eligibility.

At milestone 20, place the capstone into the **actual remaining empty position** in that task's layout; do not always assume bottom-right. For the first river layout above, that slot is top-middle. After placement, input switches to view-only. Previously completed islands do not return to a sliding state during normal visits.

## 6. Screens and navigation

1. Main menu: add a `World` entry with a small pending-reward count.
2. World map: six island nodes, locked/current/available/complete states; use compact content suited to portrait phones.
3. Island screen: name, current project, dominant 3×3 board, next unlock progress, `Play Puzzle` and Back. No building timers or extra economy.
4. Normal win popup: retain existing stars/coins; add one meta-progress row. At a milestone show reward preview and `Visit World`. `Next Level` remains available.
5. Reward claim: show earned item; claim performs a durable state change before presentation animation.
6. World task: drag/tap/keyboard-accessible input, free hint, undo and reset of the current task. No lives, countdowns or move penalties.
7. Island completion: place ninth tile, show celebration and `World Map` / `Continue Puzzles`.

Do not force the island screen after every level. If several rewards are ready, show one current task and a count of banked rewards, not a long chain of compulsory popups. Ordinary back navigation and device back must remain reliable.

## 7. Board rules and solvability

- Only orthogonally adjacent tiles slide into the single empty cell. No diagonal slides, rotations or multi-tile line slides in meta v1.
- An active board is a permutation of eight unique tile-instance IDs plus an empty marker. Reject duplicates, missing cells and multiple empties.
- Ports use N/E/S/W and a connection type (water/path/light). Traverse a graph from the source, matching opposite ports and types. Decorative touching edges alone do not count.
- Author each task from a known solved layout and scramble with legal moves. Retain an example solution for validation. Avoid moving immovable tiles into an unsolvable arrangement.
- Keep initial slice all-slidable. If later tasks add anchors, explicitly validate solvability with those restrictions.
- Hint uses a bounded search over legal states and goal predicate, outside the frame-critical input path. Cache solutions for authored states; avoid an unbounded main-thread BFS on phones.
- Difficulty targets: first island 1–3 optimal moves; middle islands 3–5; later islands 5–8. Measure with solver, not scramble length alone.
- Input locks during a move/placement animation; repeated taps must not create duplicate moves. Reset/back cancels active tweens and releases drag capture.
- On success save completion first, then play water/light effects. App termination during effects must not lose the unlock.
- Undo/reset changes only the current unsolved task arrangement, never permanent rewards.

## 8. Technical architecture

Suggested new files under `Assets/Scripts/Meta/` (names are proposed, not existing APIs):

| Component | Responsibility |
|---|---|
| `WorldMetaConfig` ScriptableObject | Six islands, reward thresholds, references and catalog version |
| `IslandDefinition` | Stable island ID, artwork, projects, map position, completion art |
| `WorldTaskDefinition` | Start layout, tile instances, connection goal, capstone slot policy, solution fixture |
| `WorldTileDefinition` | Stable tile type ID, directional ports, dry/restored sprites and effect anchors |
| `WorldMetaRules` | Pure completion-credit, eligibility and reward transition functions |
| `WorldBoardState` | Serializable logical state and move/undo operations |
| `WorldConnectionSolver` | Port graph validation and bounded hint solving |
| `WorldProgressService` | Integration with existing save lifecycle and normal-win reporting |
| `WorldMapUI`, `IslandScreenUI` | Navigation and projection of state into UI |
| `WorldBoardView`, `WorldTileView` | Layout and sprite presentation only |
| `WorldTileInput` | Tap, pointer drag, cancellation, accessibility |
| `WorldRewardPresenter` | Claim/placement UX; never owns authoritative progression |
| `IslandCelebrationController` | Water, lantern, particles and audio orchestration |
| `WorldMetaMigration` | Old-save normalization and legacy completion backfill |

Keep logical state independent from GameObjects so it can be tested without scenes. Do not reuse `GameManager.IsPlaying` to allow world interaction or call `RegisterMove()` for world slides: that would contaminate normal moves, daily activity and rewards.

Normal win integration: reconcile the stable completed-level ID into meta data inside the existing normal-win save operation, before final save and UI notification. `OnLevelWon` may refresh UI, but should not be the only durable reward source. Startup/cloud-restore reconciliation must recover a completion saved before the meta callback ran. Subscribe/unsubscribe safely; never add reward listeners repeatedly on each screen open.

## 9. 2.5D rendering and asset production

Use the project's existing UI approach first: a dedicated world board with RectTransforms/Images or SpriteRenderers as appropriate to the scene. Keep the apparent perspective baked into consistent sprites. Every cell must share the same square logical footprint and port locations. Terrain thickness can be a lower shared island layer plus per-tile shadows.

Required sprite layers/variants:

- Terrain top and edge/shadow layer; cottage, orchard, trees, garden, bridge, dock.
- Spring; dry and flowing river; dry and filled lake with identical boundaries.
- Source/port anchors at consistent tile-edge coordinates.
- Flowers, fish, butterflies, fountain glow, windows, lanterns and water highlights as separate effects.
- Festival plaza, market, windmill, lantern grove, lighthouse, stage and final arch.
- Empty recessed slot and final capstone sprite. The slot is not a permanently blank ninth texture.

Prototype artwork in `References/` is suitable for matching art direction. It is NOT a finished Unity sprite pack: source illustrations may have uneven grid divisions, baked characters/lights and inconsistent port edges. Slice/align deliberately; generate or redraw production variants with matching geometry. Do not pretend a static painted character is animated.

Start with 256–512px source tile sprites depending on screen coverage, then measure. Use SpriteAtlases grouped by island; load the visible island and unload unused artwork. Use existing audio/mute and vibration preferences. Respect safe areas and localize strings through project conventions. No remote image dependency at runtime.

Performance targets to verify, not current claims: steady 60 FPS on the agreed test device, no unbounded allocations during dragging, particle counts capped and pooled, no texture loads while sliding. Test low-end Android before selecting final atlas sizes. Use fewer effects when performance requires it. Do not add new packages before checking installed equivalents.

## 10. Save schema and migration

Add a serializable `worldMeta` field to `GameSaveData`; missing field means migration is required, not a corrupt old save. Use arrays/lists compatible with the existing `JsonUtility` serialization; do not store Unity scene references or assume dictionaries serialize.

Proposed persisted data:

```text
WorldMetaSave
  schemaVersion, catalogVersion
  completedNormalLevelIds[]
  claimedRewardIds[]
  completedTaskIds[]
  completedIslandIds[]
  lastViewedIslandId
  islandStates[]
    islandId
    activeTaskId
    layoutTileInstanceIds[9]       // one empty during a task
    taskRevision                  // invalidates obsolete authored layouts
    capstonePlaced
  tutorialFlags[]
```

Eligibility and available islands are derived from stable completed IDs and config. Completed/claimed entries are unique and idempotent. A reward can be eligible but unclaimed; a claimed reward can activate an unfinished task; task completion and island completion are separate.

All claims, completion and capstone placement are durable transactions through the existing save layer. Save every committed world slide, but never each pointer movement. A filled ninth tile implies task/island completion; validate that invariant on load.

Migration requirements:

- Scan existing `LevelSave.stars > 0` entries into stable mode-level completion IDs. `unlocked=true` alone is not completion.
- A player with 80 completed entries gets 80 credits and corresponding eligible rewards. No need to replay old normal levels. Let them perform world tasks at their own pace.
- Preserve coins, stars, best records, collection progress, settings and guest/account separation.
- Retain all four 30-entry arrays and existing cloud level-count validation. Initialize missing world-meta fields and backfill stable completion IDs without resizing normal level arrays.
- Reconcile meta after accepted cloud restores. Retain the existing cloud conflict policy; do not introduce arbitrary union merges of layouts or stale account data.
- If set-based conflict merging is later introduced, merge only monotonic achievement IDs; choose one validated task snapshot and derive eligibility afterward. Never merge board cells individually.
- Invalid saved layout: recover the affected task to its authored start, preserve legitimate completed rewards, and log a diagnostic.
- Persist completion before animation; on reload show completed island without a compulsory repeated fireworks sequence.

## 11. Festival Island final interaction

This reference demonstrates final placement, not a substitute for the preceding normal puzzles and island tasks.

1. At 120 credits and all Festival prerequisite projects finished, expose the earned final Celebration Garden tile in a reward tray. Festival milestones are 101, 103, 106, 110, 115 and 120 credits. Use `LEVEL 120 COMPLETE` and `6 islands restored · 120 levels complete` in production UI.
2. Eight existing locations remain visible. The ninth garden position is a clearly marked empty slot.
3. Support dragging onto the slot and tap-select → tap-slot. Ignore invalid drops; return the tile to the tray. Keyboard activation must also work.
4. Commit capstone/island/world completion exactly once, then animate the tile into place (approximately 0.4–0.6 seconds).
5. After it lands: illuminate all locations in a short stagger, pulse the central fountain/star, animate separate crowd sprites where available, play confetti and fireworks, then reveal `Your world is alive!`.
6. Show `World Map` and `Continue Puzzles`; normal replay remains available. Never show a ninth hole after completion.
7. Celebration audio obeys sound/music preferences; no forced volume changes. Provide reduced-motion/skip behavior. Stop expensive particles after a short celebration, leaving gentle ambient life.
8. Prototype `Phir se` is a demo reset. Production replay of an effect must not clear the player's completed island or award rewards twice.

## 12. Delivery phases and gates

### Phase A — Audit and foundation

Read repository instructions, inventory scenes/UI/save hooks, verify the existing 120-entry mapping, and specify the additive world-meta save migration. Add pure rules, definitions, serializer support and tests. Deliver the verified mapping and exact affected-file list. Do not expand the level catalog. No fabricated asset or test claims.

### Phase B — Quiet Lake playable slice

Implement actual normal win → unique completion credit → river milestone → claim → slide connection → saved lake restoration. Use real sprite art and both input methods. Add menu/world navigation and existing win-popup integration. Deliver a runnable Unity scene/build with screenshots and validation notes.

### Phase C — Complete first 20-completion journey

Implement all six milestones, banked rewards, bridge task, ninth-tile capstone and revisit behavior against the existing 120-entry catalog. Test old saves and interrupted app lifecycle. This is the main pacing checkpoint before mass art production.

### Phase D — Extend to six islands

Build five additional island definitions and artwork using the same rules and renderer. No duplicated controller logic per island. Validate every authored task with solver fixtures, thresholds and stable IDs. Ensure all 120 credits can actually be earned.

### Phase E — Festival finale and polish

Implement ninth-tile placement and world celebration. Integrate audio/preferences, localization, Android back, safe areas and performance limits. Complete end-to-end and migration testing. Produce a testable Android build using the project's existing build process; do not publish/upload without explicit instruction.

For each phase report changed files, verified behavior, test results, missing assets and remaining risks. Do not label prototypes as production complete. Continue authorized local implementation without repeated permission prompts for routine reversible work.

## 13. Required acceptance tests

| Area | Must pass |
|---|---|
| Credit accounting | First normal win adds one; repeated win/replay/star upgrade adds zero; challenge win adds zero. |
| Thresholds | Rewards eligible at exact local 1/3/6/10/15/20 boundaries; no off-by-one at 20/21, 100/101 or 119/120. Exactly six islands and 36 milestone rewards. |
| Catalog | 120 unique reachable normal IDs; four modes retain 30 entries each; no image missing or array boundary errors. |
| Migration | Fresh, existing 30-per-mode without meta, partially completed meta, 80-win player, 120-win player, cloud restore and account switch. |
| Board | One empty while active, legal orthogonal moves only, matching-port path required, authored tasks solvable. |
| Input | Tap, drag, invalid drop, fast double input, pointer cancellation, back during animation, undo/reset. |
| Persistence | Close after win, claim, slide, goal completion, final placement; resume without loss or duplication. |
| Rewards | Banked rewards survive; no currency charged; normal progression independent of world task completion. |
| Ninth tile | Active board has 8 + empty; completed board has 9; completion/replay cannot grant twice. |
| Finale | Trigger only after durable final placement; skip/reduced motion works; effects stop when leaving/backgrounded. |
| UI | Portrait phone, narrow width, notch, localization expansion, Android back, input focus and sound settings. |
| Regression | Existing normal puzzle controls, stars, coins, collection, challenges, daily features and cloud behavior work. |

Use EditMode tests for pure rules, catalogs, solver and migration; PlayMode tests/manual device checks for UI, save integration and animation lifecycle. A passing isolated C# test does not prove Android rendering or cloud behavior.

## 14. Reference package

`References/` contains:

- `quiet-lake-before-after.png`: agreed cozy 2.5D visual direction.
- `festival-final.png`: fully filled Festival Island final composition.
- `quiet-lake-sprite-atlas.png`, `festival-sprite-atlas.png`: prototype sprite artwork, requiring production preparation.
- `quiet-lake-25d.html`: drag/tap connection reference.
- `festival-island-play.html`: final-tile placement and celebration reference.
- `sliding-world-progression.html`: simplified normal puzzle → reward → island reference; its one-puzzle river threshold is not production pacing.

The HTML files are inline preview fragments, not Unity code or standalone export builds. Use them to understand behavior. No Unity scenes or production art variants have been implemented by this handoff. The packaged Festival HTML uses the updated 120-level/six-island labels. The earlier `festival-final.png` still has a baked-in `LEVEL 140 COMPLETE` ribbon: use it only as an art-direction reference and recreate that ribbon as `LEVEL 120 COMPLETE` in production; it does not override this specification.

## 15. Prompt to give Antigravity

> Implement Sliding World in this existing Unity SLIDOO project according to `Documentation/SlidingWorld/ANTIGRAVITY_HANDOFF.md`. Read it and inspect the reference package before coding. Scope is exactly 120 existing normal mode-level entries, four modes × 30, with six islands × 20 completions. Do not add levels or resize existing level arrays. Festival Island spans completions 101–120, with the finale at 120. Start with Phase A, then build the Quiet Lake production slice and continue through the defined phases. Preserve the current normal puzzle, economy, challenges and saved progress. Use 2.5D sprites matching the provided images, but use the corrected 120-level labels. Keep active boards at eight tiles plus one empty, and fill the ninth tile only on island completion. Festival's final placement must trigger the whole-island celebration. Make idempotent completion accounting, additive world-meta save migration and interruption-safe input part of the implementation. Report actual validation and any missing content honestly. Do not publish a build or replace existing player saves.
