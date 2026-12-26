using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Slidoo
{
    [ExecuteAlways]
    public sealed class WorldMetaLayout : MonoBehaviour
    {
        public RectTransform safeArea, panel;
        public LagoonMotion lagoon;
        public TMP_Text heading, subtitle;
        public Button back, close, mapPlay;
        public GameObject mapPage;
        public WorldMapCard[] cards;
        public Image[] projectStars;
        public WorldIslandView[] islands;
        public bool fitToSafeArea = true;
        public Vector2 fitPadding = new Vector2(20, 30);

        [Header("World tablet layout")]
        [Range(.59f, .8f)] public float tabletMinAspect = .60f;
        [Range(0f, .08f)] public float tabletEdgeInset = .025f;

        [Range(1f, 1.1f)] public float tabletCardScale = 1.09f;
        [Range(1f, 1.4f)] public float tabletActionScale = 1.35f;

        // The board, frame and tile coordinates stay together. Only the surrounding
        // controls need their own layout on a wider canvas.
        const float Top = 65f, Bottom = 1810f;
        readonly System.Collections.Generic.List<(RectTransform rect, Vector2 position, Vector3 scale)> originals = new();
        DrivenRectTransformTracker tracker;
        Vector2 lastSize;
        Vector3 lastSettings;

        public float PanelScale(Vector2 available, float aspect)
        {
            if (aspect < tabletMinAspect)
            {
                var size = panel.rect.size + fitPadding;
                return Mathf.Min(available.x / size.x, available.y / size.y);
            }
            return (1f - 2f * tabletEdgeInset) * Mathf.Min(available.x / 1120f, available.y / (Top + Bottom));
        }

        public void Fit(Vector2 available, float aspect)
        {
            if (aspect < tabletMinAspect || available.x <= 0 || available.y <= 0)
            {
                Restore();
                if (Application.isPlaying)
                    panel.localScale = Vector3.one * PanelScale(available, aspect);
                return;
            }

            var settings = new Vector3(tabletEdgeInset, tabletCardScale, tabletActionScale);
            if (originals.Count > 0 && lastSize == available && lastSettings == settings) return;
            Restore();
            lastSize = available;
            lastSettings = settings;
            float scale = PanelScale(available, aspect);
            float halfWidth = available.x / (2f * scale);
            Place(panel, new Vector2(0, (Bottom - Top - panel.rect.height) * .5f * scale), scale);
            float side = Mathf.Min(halfWidth - 112, 760);
            Place(back.transform, new Vector2(-side, -35), 1);
            Place(close.transform, new Vector2(side, -35), 1);

            float column = Mathf.Clamp(halfWidth * .46f, 260, 350);
            foreach (var card in cards)
            {
                var rect = (RectTransform)card.button.transform;
                var pos = rect.anchoredPosition;
                pos.x = Mathf.Sign(pos.x) * column;
                pos.y = -190 + (pos.y + 172) * tabletCardScale;
                Place(rect, pos, tabletCardScale);
            }
            Place(mapPlay.transform, new Vector2(0, -1400), 1.18f);
            foreach (var page in islands)
            {
                Place(page.play.transform, new Vector2(-225, -1436), tabletActionScale);
                Place(page.motion.transform, new Vector2(225, -1436), tabletActionScale);
            }
        }

        void Place(Transform target, Vector2 position, float scale)
        {
            var rect = (RectTransform)target;
            originals.Add((rect, rect.anchoredPosition, rect.localScale));
            tracker.Add(this, rect, DrivenTransformProperties.AnchoredPosition | DrivenTransformProperties.Scale);
            rect.anchoredPosition = position;
            rect.localScale = Vector3.one * scale;
        }

        void OnDisable() => Restore();

        void Restore()
        {
            if (originals.Count == 0) return;
            foreach (var item in originals)
            {
                if (!item.rect) continue;
                item.rect.anchoredPosition = item.position;
                item.rect.localScale = item.scale;
            }
            tracker.Clear();
            originals.Clear();
        }

#if UNITY_EDITOR
        void LateUpdate()
        {
            if (Application.isPlaying) return;
            var size = ((RectTransform)transform).rect.size;
            if (!fitToSafeArea || !panel || size.y <= 0 ||
                UnityEditor.SceneManagement.PrefabStageUtility.GetPrefabStage(gameObject) != null)
            {
                Restore();
                return;
            }
            Fit(size, size.x / size.y);
        }
#endif
    }

    [Serializable]
    public sealed class WorldMapCard
    {
        public Button button;
        public RawImage art;
        public GameObject lockIcon;
        public Image[] stars;
        public TMP_Text title, detail;
    }
}
