#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using Slidoo;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Run only in the isolated validation project, never against a player's save.
[InitializeOnLoad]
public static class ChallengePopupValidation
{
    const string Flag = "Slidoo.ChallengePopupValidation";
    static double deadline, startAt;
    static string error;
    static int checks;
    static IEnumerator<bool> flow;
    static ChallengeRuntime Runtime => ChallengeRuntime.Instance;
    static SaveManager Saves => SaveManager.Instance;
    static ChallengeRun RunState => Saves.Data.challenges.run;
    static GameObject Popup => Get<GameObject>(Runtime, "resultPopup");
    static TMP_Text Title => Get<TMP_Text>(Runtime, "resultTitle");
    static TMP_Text Action => Get<TMP_Text>(Runtime, "actionLabel");
    static Button Continue => Get<Button>(Runtime, "actionButton");
    static Button Menu => Get<Button>(Runtime, "menuButton");
    static ChallengePopupValidation()
    {
        if (!SessionState.GetBool(Flag, false)) return;
        deadline = EditorApplication.timeSinceStartup + 300;
        startAt = EditorApplication.timeSinceStartup + 8;
        EditorApplication.update += Tick;
        Application.logMessageReceived += Log;
    }
    public static void Run()
    {
        if (!Application.isBatchMode || !Application.productName.Contains("WorldMetaValidation"))
            throw new InvalidOperationException("Run in an isolated validation copy with separate player preferences.");
        SessionState.SetBool(Flag, true);
        EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");
        EditorApplication.isPlaying = true;
    }
    static T Get<T>(object target, string field) => (T)target.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(target);
    static void Set(object target, string field, object value) => target.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(target, value);
    static void Check(bool ok, string message)
    {
        if (!ok) throw new Exception(message);
        checks++; Debug.Log("CHALLENGE CHECK: " + message);
    }
    static void Log(string message, string stack, LogType type)
    {
        if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) error = message;
    }
    static void Tick()
    {
        try
        {
            EditorApplication.QueuePlayerLoopUpdate();
            if (error != null) throw new Exception("Runtime error: " + error);
            if (EditorApplication.timeSinceStartup > deadline) throw new Exception("Challenge flow timed out");
            if (!EditorApplication.isPlaying || Saves == null || Runtime == null || EditorApplication.timeSinceStartup < startAt) return;
            if (flow == null) flow = Cases().GetEnumerator();
            if (!flow.MoveNext()) Finish(0);
        }
        catch (Exception ex) { Debug.LogException(ex); Finish(1); }
    }
    static IEnumerable<bool> Ready()
    {
        while (Runtime.Preparing || BoardManager.Instance == null || !BoardManager.Instance.CanInteract) yield return true;
        Check(!Popup.activeSelf && GameManager.Instance.IsPlaying && !GameManager.Instance.IsPaused, "round ready; popup hidden and board playable");
    }
    static IEnumerable<bool> Solve()
    {
        var tier = Runtime.Tier;
        var puzzle = ChallengePuzzle.Generate(tier.board, tier.minimum, tier.maximum, RunState.seed);
        foreach (int tile in puzzle.solutionTiles)
        {
            while (!BoardManager.Instance.CanInteract) yield return true;
            BoardManager.Instance.TryTapTile(tile);
            yield return true;
        }
        while (!Popup.activeSelf) yield return true;
        Check(Get<bool>(Runtime, "waiting") && !GameManager.Instance.IsPlaying, "solved board reaches result popup and ends session");
        Check(Get<TMP_Text>(Runtime, "resultDetails").text.Contains("coins"), "result details include earned coins");
    }
    static void Click(Button button)
    {
        Check(button.isActiveAndEnabled && button.interactable, button.name + " is available");
        Canvas.ForceUpdateCanvases();
        var canvas = button.GetComponentInParent<Canvas>(); var rect = (RectTransform)button.transform;
        var pointer = new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left,
            position = RectTransformUtility.WorldToScreenPoint(canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera, rect.TransformPoint(rect.rect.center)) };
        var hits = new List<RaycastResult>(); EventSystem.current.RaycastAll(pointer, hits);
        if (hits.Count == 0 || ExecuteEvents.GetEventHandler<IPointerClickHandler>(hits[0].gameObject) != button.gameObject)
            throw new Exception(button.name + " pointer blocked by " + (hits.Count > 0 ? hits[0].gameObject.name : "no graphic") + " at " + pointer.position);
        Check(hits.Count > 0 && ExecuteEvents.GetEventHandler<IPointerClickHandler>(hits[0].gameObject) == button.gameObject, button.name + " receives pointer raycast");
        ExecuteEvents.Execute(button.gameObject, pointer, ExecuteEvents.pointerClickHandler);
    }
    static void ContinueOnce()
    {
        Click(Continue);
        string id = RunState.id; int round = RunState.round;
        Continue.onClick.Invoke(); // Deliberate duplicate delivery must not skip a round or replace a retry.
        Check(RunState.id == id && RunState.round == round, "duplicate continue delivery is ignored");
    }
    static IEnumerable<bool> Cases()
    {
        UIManager.Instance.ShowScreen(UIScreen.MainMenu);
        yield return true;
        foreach (string field in new[] { "resultPanel", "resultTitle", "resultDetails", "actionLabel", "actionButton", "menuButton" })
            Check(Get<UnityEngine.Object>(Runtime, field) != null, field + " serialized reference resolves");
        Check(Action.gameObject.activeSelf, "dynamic action label is visible");
        var actionRect = (RectTransform)Continue.transform; var menuRect = (RectTransform)Menu.transform;
        Check(actionRect.anchoredPosition.y - actionRect.rect.height / 2 > menuRect.anchoredPosition.y + menuRect.rect.height / 2, "result buttons have separate non-overlapping hit areas");
        Saves.Transact(s => { s.modes = new GameSaveData().modes; s.worldMeta = new WorldMetaSave(); s.challenges = new ChallengeSave(); s.vibrationEnabled = false; return true; });
        Saves.RefreshDaily();

        Runtime.StartChallenge(ChallengeKind.TimeRush, 0);
        foreach (bool tick in Ready()) yield return tick;
        // Only visual delays are shortened in the disposable test scene; puzzles/rules remain real.
        Set(BoardManager.Instance, "animDuration", .001f);
        Set(BoardManager.Instance, "finalTileDuration", .01f);
        Set(BoardManager.Instance, "completedImageHold", .01f);
        int coins = Saves.Data.coins;
        foreach (bool tick in Solve()) yield return tick;
        Check(Title.text == "Challenge complete!" && Action.text == "Play again" && !RunState.active, "Time Rush win offers play again");
        Check(Saves.Data.coins > coins, "win reward saved");
        coins = Saves.Data.coins; Runtime.Complete();
        Check(Saves.Data.coins == coins, "duplicate completion does not award coins twice");
        Capture("challenge-win");
        string oldId = RunState.id;
        ContinueOnce(); foreach (bool tick in Ready()) yield return tick;
        Check(RunState.id != oldId && GameManager.Instance.MoveCount == 0, "play again starts fresh run");
        coins = Saves.Data.coins;
        Set(Runtime, "deadline", 0d);
        while (!Popup.activeSelf) yield return true;
        Check(Title.text == "Challenge failed" && Get<TMP_Text>(Runtime, "resultDetails").text.Contains("Time is up"), "timer expiry displays lose result");
        Check(Saves.Data.coins == coins && !RunState.active, "loss grants no coins and ends run");
        Capture("challenge-lose");
        oldId = RunState.id;
        ContinueOnce(); foreach (bool tick in Ready()) yield return tick;
        Check(RunState.id != oldId, "retry after loss creates a playable new run");
        Runtime.Restart(); yield return true; Click(Menu);
        Check(!Runtime.Active && !Popup.activeSelf && UnityEngine.Object.FindFirstObjectByType<ChallengeHubUI>() != null, "menu returns to challenge hub");

        Runtime.StartChallenge(ChallengeKind.MoveMaster, 0);
        foreach (bool tick in Ready()) yield return tick;
        for (int i = 0; i < Runtime.Tier.moveLimit; i++) GameManager.Instance.RegisterMove();
        Runtime.OnBoardMove(false);
        yield return true; // Let the newly enabled popup complete layout before a pointer tap.
        Check(Popup.activeSelf && Get<TMP_Text>(Runtime, "resultDetails").text.Contains("No moves remaining"), "move limit displays lose result");
        ContinueOnce(); foreach (bool tick in Ready()) yield return tick;
        Check(GameManager.Instance.MoveCount == 0, "Move Master retry resets moves");
        foreach (bool tick in Solve()) yield return tick;
        Check(Title.text == "Challenge complete!", "Move Master retry can win");
        Click(Menu);

        Runtime.StartChallenge(ChallengeKind.MemoryMaster, 0);
        foreach (bool tick in Ready()) yield return tick;
        foreach (bool tick in Solve()) yield return tick;
        Check(Title.text == "Challenge complete!", "Memory Master preview and win flow works");
        Click(Menu);

        Runtime.StartChallenge(ChallengeKind.Marathon, 0);
        foreach (bool tick in Ready()) yield return tick;
        string marathonId = RunState.id;
        foreach (bool tick in Solve()) yield return tick;
        Check(RunState.round == 0 && RunState.roundFinished && Action.text == "Next round", "Marathon win offers next round");
        Capture("marathon-next-round");
        ContinueOnce(); foreach (bool tick in Ready()) yield return tick;
        Check(RunState.round == 1 && RunState.id == marathonId && RunState.lives == 3, "next round advances exactly once with same run and lives");
        coins = Saves.Data.coins;
        Set(Runtime, "deadline", 0d);
        while (!Popup.activeSelf) yield return true;
        Check(RunState.lives == 2 && Action.text == "Retry round" && Saves.Data.coins == coins, "Marathon loss consumes one life and preserves earned coins");
        Runtime.Restart();
        Check(RunState.lives == 2, "duplicate failure does not consume another life");
        Capture("marathon-retry");
        ContinueOnce(); foreach (bool tick in Ready()) yield return tick;
        Check(RunState.round == 1 && RunState.id == marathonId && RunState.lives == 2, "retry keeps current Marathon round and remaining lives");
        for (int round = 1; round < 5; round++)
        {
            foreach (bool tick in Solve()) yield return tick;
            Check(RunState.round == round, "Marathon round " + (round + 1) + " result saved");
            if (round < 4) { ContinueOnce(); foreach (bool tick in Ready()) yield return tick; }
        }
        Check(!RunState.active && Saves.Data.challenges.firstWins[12] && Action.text == "Play again", "fifth round completes Marathon and offers play again");
        Capture("marathon-complete");
        ContinueOnce(); foreach (bool tick in Ready()) yield return tick;
        Check(RunState.id != marathonId && RunState.round == 0 && RunState.lives == 3, "completed Marathon restarts with three lives");
        for (int life = 2; life >= 0; life--)
        {
            Runtime.Restart();
            yield return true;
            Check(RunState.lives == life, "Marathon failure leaves " + life + " lives");
            if (life > 0) { ContinueOnce(); foreach (bool tick in Ready()) yield return tick; }
        }
        Check(Title.text == "Marathon ended" && !RunState.active && Action.text == "Play again", "zero lives ends Marathon");
        Click(Menu);
        Check(WorldMetaRules.Count(Saves.Data) == 0, "challenge results do not grant normal-level meta credits");
        coins = Saves.Data.coins; Saves.LoadData();
        Check(Saves.Data.coins == coins && Saves.Data.challenges.firstWins[12], "earned coins and Marathon completion survive disk save reload");
    }
    static void Capture(string name)
    {
        if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null) return;
        Canvas.ForceUpdateCanvases();
        var canvas = Popup.GetComponentInParent<Canvas>();
        var oldMode = canvas.renderMode; var oldCamera = canvas.worldCamera; float oldDistance = canvas.planeDistance;
        var go = new GameObject("Challenge validation camera", typeof(Camera)); var camera = go.GetComponent<Camera>();
        camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = new Color(.12f,.08f,.05f); camera.orthographic = true;
        var target = new RenderTexture(1080,1920,24); target.Create(); camera.targetTexture = target;
        canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = camera; canvas.planeDistance = 10;
        Canvas.ForceUpdateCanvases(); camera.Render();
        var previous = RenderTexture.active; RenderTexture.active = target;
        var texture = new Texture2D(1080,1920,TextureFormat.RGB24,false); texture.ReadPixels(new Rect(0,0,1080,1920),0,0); texture.Apply();
        Directory.CreateDirectory("ValidationResults"); File.WriteAllBytes("ValidationResults/" + name + ".png",texture.EncodeToPNG());
        RenderTexture.active = previous; canvas.renderMode = oldMode; canvas.worldCamera = oldCamera; canvas.planeDistance = oldDistance;
        camera.targetTexture = null; UnityEngine.Object.Destroy(go); UnityEngine.Object.Destroy(texture); target.Release(); UnityEngine.Object.Destroy(target);
    }
    static void Finish(int code)
    {
        SessionState.SetBool(Flag,false); EditorApplication.update -= Tick; Application.logMessageReceived -= Log;
        Directory.CreateDirectory("ValidationResults");
        File.WriteAllText("ValidationResults/challenge-popup.txt", (code == 0 ? "PASS" : "FAIL") + ": " + checks + " checks; " + error);
        EditorApplication.Exit(code);
    }
}
#endif
