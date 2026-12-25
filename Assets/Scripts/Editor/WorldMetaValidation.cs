#if UNITY_EDITOR
using System;
using System.IO;
using System.Reflection;
using System.Linq;
using Slidoo;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// Batch-only integration smoke test. Never runs against the player's project preferences.
[InitializeOnLoad]
public static class WorldMetaValidation
{
    const string Flag = "Slidoo.WorldMetaValidation";
    static double deadline, next;
    static int stage = -2;
    static string runtimeError;
    static WorldMetaValidation()
    {
        if (SessionState.GetBool(Flag, false)) { deadline = EditorApplication.timeSinceStartup + 120; EditorApplication.update += Tick; Application.logMessageReceived += RecordLog; }
    }
    public static void Run()
    {
        if (!Application.isBatchMode || !Application.productName.Contains("WorldMetaValidation"))
            throw new InvalidOperationException("Use an isolated validation copy, never the player's project.");
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");
        var world = UnityEngine.Object.FindFirstObjectByType<WorldMetaUI>(FindObjectsInactive.Include);
        Require(world && PrefabUtility.IsPartOfPrefabInstance(world), "saved world instance in Edit Mode");
        var layout = world.layout;
        Require(layout.cards.Length == 6 && layout.islands.Length == 6, "six map cards and island pages");
        foreach (var page in layout.islands)
        {
            Require(page.ambient.Length > 0 && page.ambient.All(fx => fx && !fx.raycastTarget &&
                fx.transform.parent.GetComponent<WorldTileView>()), page.name + " ambient layers follow tiles without intercepting input");
            Require(PrefabUtility.IsAnyPrefabInstanceRoot(page.gameObject) && page.slots.Distinct().Count() == 9 &&
                page.tiles.Length == 9 && page.tiles.All(tile => tile && tile.art.texture && tile.button && tile.input) &&
                page.empty && page.finalInput && page.finalTile && page.claim && page.hint && page.undo && page.reset &&
                page.motion && page.celebrate && page.play, page.name + " saved layout and controls");
        }
        // Change a destination in a disposable scene and verify both serialization and actual movement.
        var slot = layout.islands[0].slots[4];
        slot.anchoredPosition = new Vector2(4, -3);
        PrefabUtility.RecordPrefabInstancePropertyModifications(slot);
        const string copy = "Assets/Scenes/WorldLayoutCheck.unity";
        Require(EditorSceneManager.SaveScene(scene, copy, true), "save layout override in validation scene");
        EditorSceneManager.OpenScene(copy);
        SessionState.SetBool(Flag, true);
        EditorApplication.isPlaying = true;
    }
    static void Require(bool ok, string text) { if (!ok) throw new Exception(text); Debug.Log("WORLD META CHECK: " + text); }
    static void RecordLog(string message, string stack, LogType type)
    {
        if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) runtimeError = message;
    }
    static void Invoke(string method, params object[] args) => typeof(WorldMetaUI).GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(WorldMetaUI.Instance, args);
    static void Capture(string name, int height = 1920)
    {
        if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null) return;
        var canvas = WorldMetaUI.Instance.GetComponent<Canvas>();
        var go = new GameObject("Validation Camera", typeof(Camera));
        var camera = go.GetComponent<Camera>(); camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = Color.black; camera.orthographic = true; camera.orthographicSize = 960;
        camera.cullingMask = 1 << 5;
        var target = new RenderTexture(1080, height, 24); target.Create(); camera.targetTexture = target;
        foreach (Transform child in canvas.GetComponentsInChildren<Transform>(true)) child.gameObject.layer = 5;
        canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = camera; canvas.planeDistance = 10;
        Canvas.ForceUpdateCanvases(); Invoke("LateUpdate"); Canvas.ForceUpdateCanvases(); camera.Render();
        var previous = RenderTexture.active; RenderTexture.active = target;
        var texture = new Texture2D(1080, height, TextureFormat.RGB24, false); texture.ReadPixels(new Rect(0, 0, 1080, height), 0, 0); texture.Apply();
        Directory.CreateDirectory("ValidationResults"); File.WriteAllBytes("ValidationResults/" + name + ".png", texture.EncodeToPNG());
        RenderTexture.active = previous; canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.worldCamera = null;
        camera.targetTexture = null; UnityEngine.Object.Destroy(go); UnityEngine.Object.Destroy(texture); target.Release(); UnityEngine.Object.Destroy(target);
    }
    static void Tick()
    {
        try
        {
            EditorApplication.QueuePlayerLoopUpdate();
            if (runtimeError != null) throw new Exception("Unity runtime error: " + runtimeError);
            if (EditorApplication.timeSinceStartup > deadline) throw new Exception("World meta smoke test timed out");
            if (!EditorApplication.isPlaying || SaveManager.Instance == null || UIManager.Instance == null || EditorApplication.timeSinceStartup < next) return;
            if (stage == -2)
            {
                stage = -1; next = EditorApplication.timeSinceStartup + 4;
                return; // isPlaying becomes true before runtime Start callbacks.
            }
            if (stage == -1)
            {
                UIManager.Instance.ShowScreen(UIScreen.MainMenu);
                stage = 0; next = EditorApplication.timeSinceStartup + 4;
                return; // Let Start callbacks and the authored splash timer finish.
            }
            if (stage == 0)
            {
                UIManager.Instance.ShowScreen(UIScreen.MainMenu);
                Require(UnityEngine.Object.FindFirstObjectByType<MainMenuUI>() != null, "main menu exists");
                foreach (string key in WorldMetaRules.Assets) Require(Resources.Load<Texture2D>("WorldMeta/" + key) != null, key + " art loaded");
                SaveManager.Instance.Transact(s => { s.modes = new GameSaveData().modes; s.worldMeta = new WorldMetaSave(); return true; });
                GameManager.Instance.StartLevel(GameMode.Easy, 0);
                GameManager.Instance.SetNormalPuzzleBudgets(3, 3);
                GameManager.Instance.OnPuzzleSolved();
                Require(WorldMetaRules.Count(SaveManager.Instance.Data) == 1, "normal win grants one meta credit");
                Require(UnityEngine.Object.FindFirstObjectByType<MainMenuUI>(FindObjectsInactive.Include).transform.Find("World Entry") != null, "main menu World entry exists");
                UIManager.Instance.ShowWinPopup(3, 0, 0, false);
                Require(UnityEngine.Object.FindFirstObjectByType<WinPopupUI>(FindObjectsInactive.Include).transform.Find("World Win Entry") != null, "normal victory World entry exists");
                GameManager.Instance.StartLevel(GameMode.Easy, 0);
                GameManager.Instance.OnPuzzleSolved();
                Require(WorldMetaRules.Count(SaveManager.Instance.Data) == 1, "replay does not duplicate meta credit");
                WorldMetaUI.Open();
                var cards = WorldMetaUI.Instance.layout.cards;
                Require(cards.All(c => c.stars.Length == 6 && c.stars.All(star => star && star.sprite)) &&
                    !cards[0].lockIcon.activeSelf && cards.Skip(1).All(c => c.lockIcon.activeSelf && !c.button.interactable),
                    "one win shows Quiet Lake and five locked cards");
                Capture("world-start");
                WorldMetaUI.CloseIfOpen();
                var data = new GameSaveData();
                for (int i = 0; i < 57; i++) data.modes[i/30].levels[i%30].stars = 1;
                SaveManager.Instance.Transact(s => { s.modes = data.modes; WorldMetaRules.Normalize(s);
                    for (int i = 0; i < 3; i++) s.worldMeta.islands[i].completedProjects = i == 2 ? 5 : 6;
                    return true; });
                WorldMetaUI.Open();
                Capture("map-57", 2240);
                var lagoon = WorldMetaUI.Instance.layout.lagoon;
                Require(lagoon && lagoon.transform.parent.name == "Backdrop" &&
                    lagoon.GetComponentsInChildren<Graphic>().All(g => !g.raycastTarget) &&
                    lagoon.GetComponentsInChildren<RawImage>().Count(g => g.texture) == 4,
                    "lagoon and four shells are behind controls and ignore taps");
                cards[2].button.onClick.Invoke();
                var orchard = WorldMetaUI.Instance.layout.islands[2];
                Require(!orchard.empty.role.gameObject.activeSelf && !orchard.empty.button.interactable &&
                    orchard.rewardTrack.gameObject.activeInHierarchy && Mathf.Approximately(orchard.rewardFill.fillAmount, .95f),
                    "57 wins shows orchard progress without premature garden prompt");
                Capture("orchard-57", 2240);
                SaveManager.Instance.Transact(s => {
                    for (int i = 27; i < 30; i++) s.modes[1].levels[i].stars = 1;
                    WorldMetaRules.Normalize(s);
                    return true;
                });
                Require(orchard.empty.transform.parent == orchard.slots[8] && orchard.empty.button.interactable &&
                    orchard.finalTray.activeInHierarchy && !orchard.rewardTrack.gameObject.activeSelf,
                    "60 wins unlocks the bottom-right harvest garden");
                Capture("orchard-60", 2240);
                WorldMetaUI.CloseIfOpen();
                for (int m = 0; m < 4; m++) for (int l = 0; l < 30; l++) data.modes[m].levels[l].stars = 1;
                data.worldMeta = null;
                var roundtrip = JsonUtility.FromJson<GameSaveData>(JsonUtility.ToJson(data));
                WorldMetaRules.Normalize(roundtrip);
                Require(WorldMetaRules.Count(roundtrip) == 120, "Unity JSON legacy backfill");
                SaveManager.Instance.Transact(s => { s.modes = roundtrip.modes; s.worldMeta = roundtrip.worldMeta; return true; });
                var entry = UnityEngine.Object.FindFirstObjectByType<WinPopupUI>().GetComponentInChildren<WorldEntryButton>();
                entry.GetComponent<Button>().onClick.Invoke();
                var screen = WorldMetaUI.Instance;
                Require(screen && screen.layout.cards.All(c => c.art.texture && c.button.interactable), "victory opens saved world and all art loads");
                Capture("world-map");
                screen.layout.close.onClick.Invoke();
                Require(!screen.gameObject.activeSelf && !WorldMetaUI.Instance, "closed world stays in scene");
                UnityEngine.Object.FindFirstObjectByType<MainMenuUI>().GetComponentInChildren<WorldEntryButton>().GetComponent<Button>().onClick.Invoke();
                Require(WorldMetaUI.Instance == screen, "main menu reopens same saved instance");
                screen.layout.cards[0].button.onClick.Invoke();
                var lake = screen.layout.islands[0];
                lake.claim.onClick.Invoke();
                Require(SaveManager.Instance.Data.worldMeta.islands[0].completedProjects == 1, "one click after reopen grants one project");
                lake.claim.onClick.Invoke();
                Require(SaveManager.Instance.Data.worldMeta.islands[0].taskActive, "river task activated");
                Require(screen.layout.projectStars.Count(star => star.gameObject.activeInHierarchy && star.color == Color.white) == 1,
                    "one restored project lights one star");
                Capture("quiet-river-task");
                lake.tiles[4].button.onClick.Invoke();
                stage++; next = EditorApplication.timeSinceStartup + 1;
            }
            else if (stage == 1)
            {
                Require(SaveManager.Instance.Data.worldMeta.islands[0].completedProjects == 2, "river slide completes and saves lake");
                var layout = WorldMetaUI.Instance.layout;
                var lake = layout.islands[0];
                Require(lake.slots[4].anchoredPosition == new Vector2(4, -3) && lake.tiles[4].transform.parent == lake.slots[4]
                    && lake.tiles[4].water.activeInHierarchy, "slide respects reloaded Edit Mode slot override");
                for (int i = 0; i < 6; i++)
                {
                    layout.back.onClick.Invoke(); layout.cards[i].button.onClick.Invoke();
                    var page = layout.islands[i];
                    Require(page.gameObject.activeInHierarchy && page.tiles.Count(t => t.gameObject.activeInHierarchy) == 8 &&
                        page.empty.gameObject.activeInHierarchy, page.name + " presents saved board");
                }
                foreach (int id in new[] { 0, 1, 2, 3, 4 })
                {
                    layout.back.onClick.Invoke();
                    layout.cards[id].button.onClick.Invoke();
                    var page = layout.islands[id];
                    var atlas = page.tiles[1].art.texture;
                    Require(page.tiles.Skip(id == 3 ? 1 : 0).All(t => t.art.texture == atlas) &&
                        page.tiles.Select(t => t.art.uvRect).Distinct().Count() == 9 &&
                        page.finalTile.GetComponentInChildren<RawImage>(true).texture == atlas,
                        page.name + " nine unique illustrations and matching garden tray");
                    Require(SaveManager.Instance.Transact(save => {
                        var state = save.worldMeta.islands[id];
                        for (int step = state.completedProjects; step < 5; step++)
                        {
                            if (!WorldMetaRules.Claim(save, id)) return false;
                            for (int n = 0; state.taskActive && n < 20; n++)
                                if (!WorldMetaRules.Move(save, id, WorldMetaRules.Hint(state.layout))) return false;
                            if (state.completedProjects != step + 1) return false;
                        }
                        return true;
                    }), page.name + " slide routes solved");
                    Require(page.finalTray.activeInHierarchy && page.empty.transform.parent == page.slots[8],
                        page.name + " bottom right garden ready");
                    Require(SaveManager.Instance.Transact(save => WorldMetaRules.Claim(save, id)) &&
                        page.tiles.Select((tile, index) => tile.transform.parent == page.slots[index] && tile.gameObject.activeInHierarchy).All(ok => ok),
                        page.name + " assembled in illustration order");
                    Capture(WorldMetaRules.Assets[id] + "-restored", 2240);
                }
                layout.back.onClick.Invoke();
                layout.cards[5].button.onClick.Invoke();
                SaveManager.Instance.Transact(s => { var f = s.worldMeta.islands[5]; f.completedProjects = 4; f.taskActive = false; f.layout = WorldMetaRules.Solved(); return true; });
                var festival = layout.islands[5];
                festival.claim.onClick.Invoke();
                Require(festival.empty.transform.parent == festival.slots[8], "festival garden goes in bottom right");
                Capture("festival-last-slot");
                Canvas.ForceUpdateCanvases();
                var drop = RectTransformUtility.WorldToScreenPoint(null, festival.empty.Rect.TransformPoint(festival.empty.Rect.rect.center));
                WorldMetaUI.Instance.DragEnd(8, true, Vector2.zero, drop, null);
                stage++; next = EditorApplication.timeSinceStartup + 1;
            }
            else
            {
                var final = SaveManager.Instance.Data.worldMeta.islands[5];
                Require(final.completedProjects == 6 && WorldMetaRules.Valid(final.layout, true), "festival ninth tile durable");
                Capture("festival-complete");
                var current = WorldMetaUI.Instance.layout;
                for (int id = 0; id < 6; id++)
                {
                    current.back.onClick.Invoke();
                    current.cards[id].button.onClick.Invoke();
                    var page = current.islands[id];
                    if (SaveManager.Instance.Data.worldMeta.reducedMotion) page.motion.onClick.Invoke();
                    Canvas.ForceUpdateCanvases();
                    var fx = page.ambient[0];
                    var mesh = fx.canvasRenderer.GetMesh();
                    Require(mesh && mesh.vertexCount > 0, page.name + " active animation geometry");
                    var before = mesh.vertices;
                    var clock = typeof(WorldTileAmbient).GetField("seconds", BindingFlags.Instance | BindingFlags.NonPublic);
                    clock.SetValue(fx, .73f);
                    fx.SetVerticesDirty();
                    Canvas.ForceUpdateCanvases();
                    Require(!before.SequenceEqual(fx.canvasRenderer.GetMesh().vertices), page.name + " movement over time");
                    page.motion.onClick.Invoke();
                    Canvas.ForceUpdateCanvases();
                    mesh = fx.canvasRenderer.GetMesh();
                    Require(id == 3 ? mesh && mesh.vertexCount > 0 : !mesh || mesh.vertexCount == 0, page.name + " reduced motion");
                    Require(current.lagoon.Reduced, page.name + " pauses lagoon");
                    page.motion.onClick.Invoke();
                    Require(!current.lagoon.Reduced, page.name + " resumes lagoon");
                    if (File.Exists("CaptureMotion.txt")) MotionPreview(id, page);
                }
                string json = SaveManager.Instance.ExportJson();
                Require(SaveManager.Instance.RestoreCloudJson(json), "cloud JSON accepts meta without resizing levels");
                Require(SaveManager.Instance.Data.worldMeta.islands[5].completedProjects == 6, "cloud restores completed island");
                WorldMetaUI.CloseIfOpen();
                Require(WorldMetaUI.Instance == null, "world screen closes");
                Directory.CreateDirectory("ValidationResults"); File.WriteAllText("ValidationResults/world-meta.txt", "PASS: art import, runtime map/all islands, normal-to-meta data, river slide, final placement, Unity JSON and cloud restore.");
                Finish(0);
            }
        }
        catch (Exception ex) { Debug.LogException(ex); Finish(1); }
    }
    static void MotionPreview(int id, WorldIslandView page)
    {
        var canvas = WorldMetaUI.Instance.GetComponent<Canvas>();
        var camera = new GameObject("Motion preview", typeof(Camera)).GetComponent<Camera>();
        camera.orthographic = true;
        camera.cullingMask = 1 << 5;
        var target = new RenderTexture(432, 768, 24);
        target.Create();
        camera.targetTexture = target;
        canvas.renderMode = RenderMode.ScreenSpaceCamera;
        canvas.worldCamera = camera;
        canvas.planeDistance = 10;
        Canvas.ForceUpdateCanvases();
        Invoke("LateUpdate");
        Canvas.ForceUpdateCanvases();
        var center = RectTransformUtility.WorldToScreenPoint(camera, page.board.position);
        var tex = new Texture2D(416,416,TextureFormat.RGB24,false);
        var clock = typeof(WorldTileAmbient).GetField("seconds", BindingFlags.Instance | BindingFlags.NonPublic);
        var previous = RenderTexture.active;
        Directory.CreateDirectory("ValidationResults/motion");
        for (int frame=0; frame<48; frame++)
        {
            foreach (var fx in page.ambient)
            {
                clock.SetValue(fx,frame/12f);
                fx.SetVerticesDirty();
            }
            Canvas.ForceUpdateCanvases();
            camera.Render();
            RenderTexture.active = target;
            tex.ReadPixels(new Rect(center.x-208,center.y-208,416,416),0,0);
            File.WriteAllBytes($"ValidationResults/motion/{id}-{frame:D2}.jpg",tex.EncodeToJPG(90));
        }
        RenderTexture.active = previous;
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.worldCamera = null;
        camera.targetTexture = null;
        target.Release();
        UnityEngine.Object.Destroy(target);
        UnityEngine.Object.Destroy(tex);
        UnityEngine.Object.Destroy(camera.gameObject);
    }
    static void Finish(int code) { SessionState.SetBool(Flag, false); EditorApplication.update -= Tick; Application.logMessageReceived -= RecordLog; EditorApplication.Exit(code); }
}
#endif
