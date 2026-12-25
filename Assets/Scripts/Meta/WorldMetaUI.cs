using System;
using System.Collections;
using System.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Slidoo
{
    // Prefab layout is authored in Edit Mode; this controller binds state and input.
    public sealed class WorldMetaUI : MonoBehaviour
    {
        public static WorldMetaUI Instance { get; private set; }
        public WorldMetaLayout layout;
        readonly RawImage[] tileImages = new RawImage[9];
        readonly RectTransform[] tileRects = new RectTransform[9];
        readonly Color[] cardColors = new Color[6], cardArtColors = new Color[6];
        int island = -1, generation;
        bool mutating, busy, selected, resumeGame, bound;
        string account;
        SaveManager saves;
        WorldIslandView View => layout.islands[island];
        WorldIslandSave State => saves.Data.worldMeta.islands[island];
        TMP_Text message => View.message;
        RectTransform panel => layout.panel;
        static string T(string text) => LanguageCatalog.Translate(text, GameLanguage.Code);

        // A preview saved with its canvas active must not cover the main menu.
        void Awake() { if (Instance != this) gameObject.SetActive(false); }
        public static void Open()
        {
            if (Instance != null || SaveManager.Instance == null) return;
            var screen = FindFirstObjectByType<WorldMetaUI>(FindObjectsInactive.Include);
            if (screen == null)
            {
                var prefab = Resources.Load<WorldMetaUI>("WorldMeta/SlidingWorld");
                if (prefab == null) { Debug.LogError("Sliding World prefab is missing. Install the saved World prefabs."); return; }
                screen = Instantiate(prefab);
            }
            Instance = screen;
            screen.gameObject.SetActive(true); screen.Initialize();
        }
        void Initialize()
        {
            Bind();
            Instance = this; saves = SaveManager.Instance; account = saves.ActiveAccountId;
            WorldMetaRules.Normalize(saves.Data);
            resumeGame = GameManager.Instance != null && GameManager.Instance.IsPlaying && !GameManager.Instance.IsPaused;
            if (resumeGame) GameManager.Instance.PauseGame();
            saves.OnDataSaved += OnSaved; GameLanguage.Changed += OnLanguage;
            DrawMap();
        }
        void Bind()
        {
            if (bound) return;
            layout.back.onClick.AddListener(Back); layout.close.onClick.AddListener(CloseIfOpen);
            layout.mapPlay.onClick.AddListener(PlayPuzzle);
            for (int i = 0; i < 6; i++)
            {
                int id = i; var card = layout.cards[i]; var view = layout.islands[i];
                cardColors[i] = card.button.image.color; cardArtColors[i] = card.art.color;
                card.button.onClick.AddListener(() => Visit(id));
                view.hint.onClick.AddListener(Hint); view.undo.onClick.AddListener(() => TaskControl(true));
                view.reset.onClick.AddListener(() => TaskControl(false)); view.claim.onClick.AddListener(Claim);
                view.celebrate.onClick.AddListener(Celebrate); view.play.onClick.AddListener(PlayPuzzle);
                view.motion.onClick.AddListener(() => { Change(d => { d.worldMeta.reducedMotion = !d.worldMeta.reducedMotion; return true; }); DrawIsland(); });
                view.finalTile.onClick.AddListener(() => { selected = true; message.text = T("Tap the empty slot to place your garden"); });
                view.finalInput.owner = this; view.finalInput.tile = 8; view.finalInput.capstone = true;
                BindTile(view.empty, -1);
                for (int tile = 0; tile < 9; tile++) BindTile(view.tiles[tile], tile);
            }
            bound = true;
        }
        void BindTile(WorldTileView tile, int id)
        {
            tile.CaptureLayout(); tile.input.owner = this; tile.input.tile = id;
            tile.button.onClick.AddListener(() => TilePressed(id));
        }
        void LateUpdate()
        {
            if (Instance != this || !layout.fitToSafeArea) return;
            Rect a = Screen.safeArea; var safe = layout.safeArea;
            safe.anchorMin = new Vector2(a.xMin / Screen.width, a.yMin / Screen.height);
            safe.anchorMax = new Vector2(a.xMax / Screen.width, a.yMax / Screen.height);
            safe.offsetMin = safe.offsetMax = Vector2.zero;
            var size = safe.rect.size;
            panel.localScale = Vector3.one * Mathf.Min(size.x / (panel.rect.width + layout.fitPadding.x), size.y / (panel.rect.height + layout.fitPadding.y));
        }
        void OnSaved()
        {
            if (mutating || Instance != this) return;
            if (account != saves.ActiveAccountId) { CloseIfOpen(); return; }
            if (island < 0) DrawMap(); else DrawIsland();
        }
        void OnLanguage() { if (island < 0) DrawMap(); else DrawIsland(); }
        void ClearBody()
        {
            if (layout.lagoon) layout.lagoon.SetReduced(saves.Data.worldMeta.reducedMotion);
            generation++; StopAllCoroutines(); busy = false; selected = false;
            panel.GetComponent<WorldCelebration>()?.Stop();
            var confetti = panel.Find("Win Confetti (Runtime)");
            if (confetti != null) { confetti.gameObject.SetActive(false); Destroy(confetti.gameObject); }
            layout.mapPage.SetActive(false);
            foreach (var v in layout.islands) v.gameObject.SetActive(false);
            Array.Clear(tileImages, 0, 9); Array.Clear(tileRects, 0, 9);
        }
        static void ShowStars(Image[] stars, int completed)
        {
            if (stars == null) return;
            for (int i = 0; i < stars.Length; i++)
            {
                if (!stars[i]) continue;
                stars[i].gameObject.SetActive(completed >= 0);
                stars[i].color = i < completed ? Color.white : new Color(.39f, .33f, .28f, .82f);
            }
        }
        void DrawMap()
        {
            ClearBody(); island = -1; layout.mapPage.SetActive(true);
            ShowStars(layout.projectStars, -1);
            layout.heading.text = T("Sliding World"); layout.subtitle.text = WorldMetaRules.Count(saves.Data) + "/120  ·  " + T("Unique levels completed");
            for (int i = 0; i < 6; i++)
            {
                var card = layout.cards[i]; bool available = WorldMetaRules.Available(saves.Data, i);
                card.button.interactable = available;
                if (card.lockIcon) card.lockIcon.SetActive(!available);
                ShowStars(card.stars, available ? saves.Data.worldMeta.islands[i].completedProjects : -1);
                card.art.color = cardArtColors[i] * (available ? Color.white : new Color(.5f, .5f, .5f));
                card.button.image.color = cardColors[i] * (available ? Color.white : new Color(.7f, .7f, .7f));
                card.title.text = WorldMetaRules.Names[i];
                card.detail.gameObject.SetActive(!available);
                if (!available) card.detail.text = (i * 20 + 1) + "–" + (i * 20 + 20) + "  ·  " + T("Locked");
            }
        }
        void Visit(int id)
        {
            if (!WorldMetaRules.Available(saves.Data, id)) return;
            island = id; Change(d => { d.worldMeta.lastIsland = id; return true; }); DrawIsland();
        }
        void DrawIsland()
        {
            ClearBody(); var s = State; var v = View; v.gameObject.SetActive(true);
            if (v.ambient != null)
                foreach (var fx in v.ambient)
                    if (fx) fx.SetReduced(saves.Data.worldMeta.reducedMotion);
            layout.heading.text = WorldMetaRules.Names[island];
            ShowStars(layout.projectStars, s.completedProjects);
            layout.subtitle.text = island == 5 && WorldMetaRules.Count(saves.Data) == 120 ? T("Level 120 complete") :
                s.completedProjects == 6 ? T("Island complete") : T(WorldMetaRules.Projects[island][s.completedProjects]);
            foreach (var tile in v.tiles) tile.gameObject.SetActive(false);
            v.empty.gameObject.SetActive(false);
            for (int pos = 0; pos < 9; pos++)
            {
                int id = s.layout[pos]; var tile = id < 0 ? v.empty : v.tiles[id];
                v.Place(tile, pos); tile.gameObject.SetActive(true);
                if (id < 0)
                {
                    bool canPlace = s.completedProjects == 5 && Eligible();
                    tile.role.gameObject.SetActive(canPlace || s.taskActive);
                    tile.role.text = canPlace ? T("Place garden here") : T("Empty");
                    tile.button.interactable = canPlace; continue;
                }
                bool restored = s.completedProjects >= 5 || (id == 0 && s.completedProjects >= 1) || ((id == 3 || id == 4 || id == 5) && s.completedProjects >= 2) || (id == 6 && s.completedProjects >= 3) || (id == 7 && s.completedProjects >= 4);
                if (tile.restoredArt != null) { tile.restoredArt.gameObject.SetActive(s.completedProjects >= 2); tile.art.gameObject.SetActive(s.completedProjects < 2); }
                tile.Tint(restored); tileImages[id] = tile.VisibleArt; tileRects[id] = tile.Rect;
                if (tile.water != null) tile.water.SetActive(island == 0 && id == 4 && s.completedProjects >= 2);
                tile.role.gameObject.SetActive(s.taskActive && id >= 3 && id <= 5);
                if (id >= 3 && id <= 5) tile.role.text = T(id == 3 ? "Source" : id == 4 ? "Connect" : "Destination");
                tile.button.interactable = s.taskActive;
            }
            bool eligible = Eligible(), complete = s.completedProjects == 6;
            bool waiting = !eligible && !complete && !s.taskActive;
            if (waiting)
                layout.subtitle.text = T("Level") + " " + WorldMetaRules.Threshold(island, s.completedProjects) + "  ·  " + layout.subtitle.text;
            if (v.rewardTrack && v.rewardFill)
            {
                v.rewardTrack.gameObject.SetActive(waiting);
                if (waiting)
                {
                    int end = WorldMetaRules.Threshold(island, s.completedProjects);
                    v.rewardFill.fillAmount = Mathf.Clamp01(WorldMetaRules.Count(saves.Data) / (float)end);
                }
            }
            v.taskControls.SetActive(s.taskActive); v.completeControls.SetActive(complete);
            v.finalTray.SetActive(!s.taskActive && eligible && s.completedProjects == 5);
            v.claim.gameObject.SetActive(!s.taskActive && eligible && s.completedProjects < 5);
            v.moves.text = s.moves + " " + T("Moves");
            v.completion.text = T("All nine tiles restored");
            v.finalHelp.text = T("Drag final tile into empty slot");
            v.motionLabel.text = T(saves.Data.worldMeta.reducedMotion ? "Effects: reduced" : "Effects: full");
            message.text = s.taskActive ? T("Slide tiles to connect source and destination") : complete ? T(island == 5 ? "Your world is alive!" : "Island restored!") : eligible ? T("Reward ready") : T("Next reward") + ": " + WorldMetaRules.Count(saves.Data) + "/" + WorldMetaRules.Threshold(island, s.completedProjects);
        }

        bool Eligible() => State.completedProjects < 6 && WorldMetaRules.Count(saves.Data) >= WorldMetaRules.Threshold(island, State.completedProjects);
        bool Change(Func<GameSaveData, bool> action)
        {
            mutating = true;
            try { return saves.Transact(action); }
            finally { mutating = false; }
        }
        void Claim()
        {
            if (busy || !Change(d => WorldMetaRules.Claim(d, island))) return;
            AudioManager.Instance?.PlayUnlock(); DrawIsland();
        }
        void TilePressed(int tile)
        {
            if (busy) return;
            if (tile < 0) { if (selected && Eligible()) PlaceFinal(); else if (message != null) message.text = T("Select the final garden tile first"); return; }
            if (!State.taskActive) return;
            int start = Array.IndexOf(State.layout, tile), empty = Array.IndexOf(State.layout, -1);
            if (!WorldMetaRules.Adjacent(start, empty)) { message.text = T("Choose a tile beside the empty slot"); return; }
            StartCoroutine(Slide(tile, empty));
        }
        IEnumerator Slide(int tile, int empty)
        {
            busy = true;
            bool won = false;
            if (!Change(d => WorldMetaRules.Move(d, island, tile))) { busy = false; yield break; }
            won = !State.taskActive;
            AudioManager.Instance?.PlayTileSlide();
            var r = tileRects[tile]; Vector3 from = r.position;
            View.Place(View.tiles[tile], empty);
            Vector3 to = r.position;
            for (float t = 0; t < .18f && !saves.Data.worldMeta.reducedMotion; t += Time.unscaledDeltaTime)
            {
                r.position = Vector3.Lerp(from, to, t / .18f);
                yield return null;
            }
            DrawIsland(); if (won) Celebrate();
        }
        public bool CanDrag(int tile, bool capstone)
        {
            if (busy || island < 0) return false;
            if (capstone) return State.completedProjects == 5 && Eligible();
            return tile >= 0 && State.taskActive && WorldMetaRules.Adjacent(Array.IndexOf(State.layout, tile), Array.IndexOf(State.layout, -1));
        }
        public void DragEnd(int tile, bool capstone, Vector2 start, Vector2 end, Camera camera)
        {
            if (!CanDrag(tile, capstone)) return;
            if (capstone)
            {
                int empty = Array.IndexOf(State.layout, -1);
                if (RectTransformUtility.RectangleContainsScreenPoint(View.empty.Rect, end, camera)) { PlaceFinal(); return; }
                selected = true; message.text = T("Drop inside the empty slot, or tap it"); return;
            }
            int index = Array.IndexOf(State.layout, tile), z = Array.IndexOf(State.layout, -1);
            Vector2 direction = RectTransformUtility.WorldToScreenPoint(camera, View.slots[z].position)
                - RectTransformUtility.WorldToScreenPoint(camera, View.slots[index].position);
            direction.Normalize();
            Vector2 delta = end - start;
            if (Vector2.Dot(delta.normalized, direction) > .65f && delta.magnitude > 15) TilePressed(tile);
        }
        void PlaceFinal()
        {
            if (busy || !Change(d => WorldMetaRules.Claim(d, island))) return;
            DrawIsland(); StartCoroutine(FinalPlacement());
        }
        IEnumerator FinalPlacement()
        {
            busy = true;
            var tile = tileRects[8]; var scale = tile.localScale;
            for (float t = 0; t < .45f && !saves.Data.worldMeta.reducedMotion; t += Time.unscaledDeltaTime)
            {
                tile.localScale = scale * Mathf.Lerp(.65f, 1f, t / .45f);
                yield return null;
            }
            tile.localScale = scale;
            busy = false; Celebrate();
        }
        void TaskControl(bool undo)
        {
            if (busy) return;
            if (Change(d => WorldMetaRules.ResetTask(d, island, undo))) DrawIsland();
        }
        async void Hint()
        {
            if (busy || !State.taskActive) return;
            busy = true; int token = generation; int[] copy = (int[])State.layout.Clone();
            message.text = T("Finding a route...");
            int tile = await Task.Run(() => WorldMetaRules.Hint(copy));
            if (this == null || token != generation) return;
            busy = false;
            if (tile >= 0 && tileImages[tile] != null) { tileImages[tile].color = new Color(1, .86f, .45f); message.text = T("Slide the highlighted tile into the empty slot"); }
            else message.text = T("Reset this task for a shorter route");
        }
        void Celebrate()
        {
            AudioManager.Instance?.PlayWin();
            if (!saves.Data.worldMeta.reducedMotion)
            {
                WinConfetti.Play(panel, null, island == 5 ? 100 : 45, 4);
                panel.GetComponent<WorldCelebration>().Play(tileImages, island == 5 && State.completedProjects == 6);
            }
        }
        void PlayPuzzle()
        {
            CloseIfOpen();
            for (int m = 0; m < 4; m++) if (SaveManager.Instance.Data.modes[m].modeUnlocked)
                for (int l = 0; l < 30; l++)
                {
                    var level = SaveManager.Instance.Data.modes[m].levels[l];
                    if (level.unlocked && level.stars == 0) { LevelController.Instance.LoadLevel((GameMode)m, l); return; }
                }
            UIManager.Instance.ShowScreen(UIScreen.ModeSelect);
        }
        void Back() { if (island >= 0) DrawMap(); else CloseIfOpen(); }
        public static bool CloseOnBack() { if (Instance == null) return false; Instance.Back(); return true; }
        public static void CloseIfOpen()
        {
            if (Instance == null) return;
            var current = Instance; Instance = null;
            if (current.resumeGame && GameManager.Instance != null && GameManager.Instance.IsPlaying) GameManager.Instance.ResumeGame();
            current.gameObject.SetActive(false);
        }
        void OnDisable()
        {
            generation++; StopAllCoroutines();
            if (saves != null) saves.OnDataSaved -= OnSaved;
            GameLanguage.Changed -= OnLanguage;
            if (Instance == this) Instance = null;
        }
    }
}
