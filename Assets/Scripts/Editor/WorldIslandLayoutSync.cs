using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using System.Linq;

namespace Slidoo.EditorTools
{
    public static class WorldIslandLayoutSync
    {
        const string Action = "Match Little Village controls";
        const string Request = "Library/ApplyLittleVillageLayout.once";

        [InitializeOnLoadMethod]
        static void Schedule()
        {
            if (!System.IO.File.Exists(Request)) return;
            EditorApplication.delayCall += () =>
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode ||
                    SceneManager.GetActiveScene().path != "Assets/Scenes/SampleScene.unity") return;
                if (Apply()) System.IO.File.Delete(Request);
            };
        }

        [MenuItem("Slidoo/World/Match Little Village controls")]
        static void Run() => Apply();

        public static bool Apply()
        {
            if (Application.isPlaying) return false;
            var layout = Object.FindObjectsByType<WorldMetaLayout>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .FirstOrDefault(x => x.gameObject.scene == SceneManager.GetActiveScene());
            if (!layout || layout.islands.Length != 6 || layout.islands.Any(x => !x)) return false;
            var source = layout.islands.FirstOrDefault(x => x.name == "Little Village");
            if (!source) return false;
            var sample = Controls(source);
            if (sample.Any(x => !x) || layout.islands.Any(page => Controls(page).Any(x => !x))) return false;

            Undo.IncrementCurrentGroup();
            var group = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName(Action);
            int changes = 0;
            if (layout.fitPadding.y < 410f)
            {
                Undo.RecordObject(layout, Action);
                layout.fitPadding.y = 410f;
                PrefabUtility.RecordPrefabInstancePropertyModifications(layout);
            }
            var moves = source.moves.rectTransform;
            if (Mathf.Approximately(moves.anchoredPosition.y, -1220f))
            {
                Undo.RecordObject(moves, Action);
                moves.anchoredPosition += new Vector2(0, 20);
                PrefabUtility.RecordPrefabInstancePropertyModifications(moves);
            }
            foreach (var page in layout.islands)
            {
                if (page == source) continue;
                var targets = Controls(page);
                for (int i = 0; i < sample.Length; ++i)
                {
                    var from = sample[i];
                    var to = targets[i];
                    if (from.sizeDelta == to.sizeDelta && from.anchoredPosition == to.anchoredPosition) continue;
                    Undo.RecordObject(to, Action);
                    to.sizeDelta = from.sizeDelta;
                    to.anchoredPosition = from.anchoredPosition;
                    PrefabUtility.RecordPrefabInstancePropertyModifications(to);
                    ++changes;
                }
            }
            Undo.CollapseUndoOperations(group);
            SceneView.RepaintAll();
            Debug.Log($"[World] Matched Little Village across five islands. {changes} controls updated.", layout);
            return true;
        }

        static RectTransform[] Controls(WorldIslandView page) => new[]
        {
            page.transform.Find("Hibiscus panel") as RectTransform,
            page.message.rectTransform, page.rewardTrack.rectTransform, page.rewardFill.rectTransform,
            page.taskControls.transform as RectTransform, page.moves.rectTransform,
            page.hint.transform as RectTransform, page.undo.transform as RectTransform, page.reset.transform as RectTransform,
            page.claim.transform as RectTransform, page.play.transform as RectTransform, page.motion.transform as RectTransform,
            page.completeControls.transform as RectTransform, page.completion.rectTransform, page.celebrate.transform as RectTransform,
            page.finalTray.transform as RectTransform, page.finalTile.transform as RectTransform, page.finalHelp.rectTransform
        };
    }
}
