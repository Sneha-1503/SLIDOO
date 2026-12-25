using Slidoo;
using UnityEditor;
using UnityEngine;

namespace Slidoo.EditorTools
{
    [CustomEditor(typeof(WorldMetaLayout))]
    public class WorldMetaLayoutEditor : Editor
    {
        public override void OnInspectorGUI()
        {
            var layout = (WorldMetaLayout)target;
            if (!Application.isPlaying && !EditorUtility.IsPersistent(layout))
            {
                EditorGUILayout.LabelField("Edit Mode preview", EditorStyles.boldLabel);
                EditorGUILayout.BeginHorizontal();
                if (GUILayout.Button("World Map")) Preview(layout, -1);
                if (GUILayout.Button("Hide World")) Preview(layout, -2);
                EditorGUILayout.EndHorizontal();
                for (int i = 0; i < layout.islands.Length; i += 2)
                {
                    EditorGUILayout.BeginHorizontal();
                    for (int j = i; j < Mathf.Min(i + 2, layout.islands.Length); j++)
                        if (layout.islands[j] && GUILayout.Button(layout.islands[j].name)) Preview(layout, j);
                    EditorGUILayout.EndHorizontal();
                }
                foreach (var page in layout.islands)
                    if (page && page.gameObject.activeInHierarchy) Controls(page);
                if (layout.mapPage && layout.mapPage.activeInHierarchy)
                {
                    EditorGUILayout.BeginHorizontal();
                    if (GUILayout.Button("Preview first unlock")) PreviewLocks(layout, true);
                    if (GUILayout.Button("Show all islands")) PreviewLocks(layout, false);
                    EditorGUILayout.EndHorizontal();
                }
                EditorGUILayout.HelpBox("Preview changes visibility only. Use Hide World when finished. Play Mode uses the saved player progress.", MessageType.Info);
            }
            DrawDefaultInspector();
        }

        static void PreviewLocks(WorldMetaLayout layout, bool firstOnly)
        {
            for (int i = 1; i < layout.cards.Length; i++)
            {
                var card = layout.cards[i];
                if (!card.lockIcon || card.stars == null) continue;
                Show(card.lockIcon, firstOnly);
                if (card.detail) Show(card.detail.gameObject, firstOnly);
                foreach (var star in card.stars)
                    if (star) Show(star.gameObject, !firstOnly);
            }
        }

        static void Preview(WorldMetaLayout layout, int index)
        {
            Show(layout.gameObject, index != -2);
            Show(layout.mapPage, index < 0);
            if (layout.projectStars != null)
                foreach (var star in layout.projectStars)
                    if (star) Show(star.gameObject, index >= 0);
            for (int i = 0; i < layout.islands.Length; i++)
                if (layout.islands[i]) Show(layout.islands[i].gameObject, i == index);
            SceneView.RepaintAll();
        }

        internal static void Controls(WorldIslandView page)
        {
            EditorGUILayout.LabelField("Visible controls", EditorStyles.boldLabel);
            EditorGUILayout.BeginHorizontal();
            string[] labels = { "Claim", "Slide", "Final tile", "Complete" };
            for (int i = 0; i < labels.Length; i++)
            {
                if (!GUILayout.Button(labels[i])) continue;
                Show(page.claim.gameObject, i == 0);
                Show(page.taskControls, i == 1);
                Show(page.finalTray, i == 2);
                Show(page.completeControls, i == 3);
                Show(page.empty.gameObject, i == 1 || i == 2);
                Show(page.tiles[8].gameObject, i != 1 && i != 2);
                for (int j = 3; j <= 5; j++) Show(page.tiles[j].role.gameObject, i == 1);
            }
            EditorGUILayout.EndHorizontal();
        }

        static void Show(GameObject go, bool active)
        {
            if (!go || go.activeSelf == active) return;
            Undo.RecordObject(go, "Preview Sliding World");
            go.SetActive(active);
            if (PrefabUtility.IsPartOfPrefabInstance(go)) PrefabUtility.RecordPrefabInstancePropertyModifications(go);
        }
    }

    [CustomEditor(typeof(WorldIslandView))]
    public class WorldIslandViewEditor : Editor
    {
        public override void OnInspectorGUI()
        {
            var page = (WorldIslandView)target;
            if (!Application.isPlaying && !EditorUtility.IsPersistent(page) && page.claim && page.tiles?.Length == 9)
                WorldMetaLayoutEditor.Controls(page);
            DrawDefaultInspector();
        }
    }
}
