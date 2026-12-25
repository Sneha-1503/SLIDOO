using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Slidoo
{
    [ExecuteAlways]
    public sealed class LeaderboardView : MonoBehaviour
    {
        public RawImage portrait;
        public TMP_Text rank, score;
        [Tooltip("Optional highlight objects for Global, Friends and Weekly. Leave empty to use button tint only.")]
        public GameObject[] selected;
        [Header("Responsive layout (canvas units)")]
        [SerializeField] private bool responsive = true;
        [SerializeField, Min(0)] private float listTop = 375;
        [SerializeField, Min(0)] private float listBottom = 367;
        [SerializeField] private float standingFromBottom = 276;
        [SerializeField] private float refreshFromBottom = 149;
        [SerializeField] private Vector2 backInset = new Vector2(8, 8);
        [SerializeField, Min(64)] private float backSize = 100;
        [SerializeField, Min(300)] private float minListHeight = 460;
        [SerializeField, Min(400)] private float maxListHeight = 1300;

        [Tooltip("Limit tall phones to full rows without stretching the board. Tablets use the available height.")]
        [SerializeField, Range(5, 14)] private int phoneRows = 8;
        [SerializeField, Range(.52f, .68f)] private float phoneAspect = .60f;

        private RectTransform panel, header, list, standing, refresh, back;
        private ProfilePanelFit fitter;
        private VerticalLayoutGroup rows;
        private LeaderboardRow template;
        private Canvas root;
        private Rect lastParent, lastSafe, lastPixels;
        private bool fitting, driven;
        private DrivenRectTransformTracker tracker;
        private Vector2 panelPosition, panelSize, backPosition, backDimensions, backMin, backMax;
        private float listY, listHeight, standingY, refreshY;

        private void OnEnable()
        {
            panel = (RectTransform)transform;
            header = transform.Find("Wooden Header") as RectTransform;
            list = transform.Find("RankingsScroll") as RectTransform;
            standing = transform.Find("Your Standing") as RectTransform;
            refresh = transform.Find("Btn_RankingsAction") as RectTransform;
            back = transform.Find("Btn_Back") as RectTransform;
            rows = list ? list.GetComponentInChildren<VerticalLayoutGroup>(true) : null;
            template = rows ? rows.GetComponentInChildren<LeaderboardRow>(true) : null;
            fitter = GetComponent<ProfilePanelFit>();
            root = GetComponentInParent<Canvas>()?.rootCanvas;
            lastParent = default;
            if (fitter) fitter.Fit();
#if UNITY_EDITOR
            if (!Application.isPlaying) UnityEditor.EditorApplication.delayCall += PreviewSamples;
#endif
        }

#if UNITY_EDITOR
        private void PreviewSamples()
        {
            if (!this || !isActiveAndEnabled || UnityEditor.EditorApplication.isPlayingOrWillChangePlaymode ||
                !gameObject.scene.IsValid() || !rows || !template || rows.transform.childCount != 1) return;
            var ui = GetComponentInParent<PlayerProfileUI>(true);
            if (!ui || !ui.showSampleRankings || !ui.rankingsScroll || !ui.rankingsRowTemplate ||
                ui.rankingsScroll.content != rows.transform) return;
            ui.AddSampleRows(false, true);
        }
#endif

        private void OnDisable()
        {
            Restore();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.delayCall -= PreviewSamples;
            if (!Application.isPlaying && rows)
            {
                var content = rows.transform;
                UnityEditor.EditorApplication.delayCall += () =>
                {
                    if (!content || (this && isActiveAndEnabled)) return;
                    for (int i = content.childCount - 1; i >= 0; i--)
                    {
                        var item = content.GetChild(i).gameObject;
                        if ((item.hideFlags & HideFlags.DontSaveInEditor) != 0 && item.name.StartsWith("Sample "))
                            DestroyImmediate(item);
                    }
                };
            }
#endif
        }

        private void Restore()
        {
            if (!driven) return;
            fitting = true;
            tracker.Clear();
            driven = false;
            if (panel) { panel.sizeDelta = panelSize; panel.anchoredPosition = panelPosition; }
            if (list) { SetHeight(list, listHeight); SetY(list, listY); }
            if (standing) SetY(standing, standingY);
            if (refresh) SetY(refresh, refreshY);
            if (back)
            {
                back.anchorMin = backMin;
                back.anchorMax = backMax;
                back.sizeDelta = backDimensions;
                back.anchoredPosition = backPosition;
            }
            fitting = false;
        }

        private void Track()
        {
            if (driven) return;
            panelSize = panel.sizeDelta;
            panelPosition = panel.anchoredPosition;
            listY = list.anchoredPosition.y;
            listHeight = list.sizeDelta.y;
            standingY = standing.anchoredPosition.y;
            refreshY = refresh.anchoredPosition.y;
            backMin = back.anchorMin;
            backMax = back.anchorMax;
            backPosition = back.anchoredPosition;
            backDimensions = back.sizeDelta;
            const DrivenTransformProperties y = DrivenTransformProperties.AnchoredPositionY;
            tracker.Add(this, panel, DrivenTransformProperties.AnchoredPosition | DrivenTransformProperties.SizeDeltaY);
            tracker.Add(this, list, y | DrivenTransformProperties.SizeDeltaY);
            tracker.Add(this, standing, y);
            tracker.Add(this, refresh, y);
            tracker.Add(this, back, DrivenTransformProperties.Anchors | DrivenTransformProperties.AnchoredPosition | DrivenTransformProperties.SizeDelta);
            driven = true;
        }

        private static void SetY(RectTransform t, float value)
        {
            t.anchoredPosition = new Vector2(t.anchoredPosition.x, value);
        }

        private static void SetHeight(RectTransform t, float value)
        {
            t.sizeDelta = new Vector2(t.sizeDelta.x, value);
        }

        private void OnValidate() => lastParent = default;

        private void LateUpdate()
        {
            if (!fitter || !(transform.parent is RectTransform parent)) return;
            if (lastParent != parent.rect || lastSafe != Screen.safeArea ||
                (root && lastPixels != root.pixelRect)) fitter.Fit();
        }

        private Rect Available(RectTransform parent)
        {
            lastParent = parent.rect;
            lastSafe = Screen.safeArea;
            lastPixels = root ? root.pixelRect : default;
            if (!root || root.renderMode == RenderMode.WorldSpace || lastSafe.width <= 0 || lastSafe.height <= 0)
                return lastParent;
            var camera = root.renderMode == RenderMode.ScreenSpaceOverlay ? null : root.worldCamera;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, lastSafe.min, camera, out var min) ||
                !RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, lastSafe.max, camera, out var max))
                return lastParent;
            min = Vector2.Max(min, lastParent.min);
            max = Vector2.Min(max, lastParent.max);
            return max.x > min.x && max.y > min.y ? new Rect(min, max - min) : lastParent;
        }

        internal bool Fit(RectTransform parent, float widthFraction, float heightFraction)
        {
            if (fitting) return true;
            if (!isActiveAndEnabled || !panel || !list || !standing || !refresh || !back) return false;
            Rect safe = Available(parent);
            if (!responsive) { Restore(); return false; }
            if (safe.width <= 0 || safe.height <= 0 || panel.rect.width <= 0) return false;
            fitting = true;
            try
            {
                Track();
                float overhang = header ? Mathf.Max(0, header.anchoredPosition.y + header.rect.yMax * header.localScale.y) : 0;
                float fixedSpace = listTop + listBottom + overhang;
                float available = safe.height * heightFraction;
                float scale = Mathf.Min(safe.width * widthFraction / panel.rect.width, available / (fixedSpace + minListHeight));
                float viewport = Mathf.Clamp(available / scale - fixedSpace, minListHeight, Mathf.Max(minListHeight, maxListHeight));
                // Start at a whole card boundary on both compact tablets and tall phones.
                if (rows && template)
                {
                    float podium = rows.padding.vertical + 3 * template.podiumHeight + 2 * rows.spacing;
                    float step = Mathf.Max(1, template.regularHeight + rows.spacing);
                    int minRows = Mathf.Max(0, Mathf.CeilToInt((minListHeight - podium) / step));
                    int maxRows = Mathf.Max(minRows, Mathf.FloorToInt((maxListHeight - podium) / step));
                    if (parent.rect.width < parent.rect.height * phoneAspect)
                        maxRows = Mathf.Clamp(phoneRows - 3, minRows, maxRows);
                    int count = Mathf.Clamp(Mathf.RoundToInt((viewport - podium) / step), minRows, maxRows);
                    viewport = podium + count * step;
                    scale = Mathf.Min(scale, available / (fixedSpace + viewport));
                }
                float height = listTop + viewport + listBottom;
                SetHeight(panel, height);
                panel.localScale = new Vector3(scale, scale, 1);
                panel.anchoredPosition = safe.center - parent.rect.center - Vector2.up * (overhang * scale * .5f);
                SetHeight(list, viewport);
                SetY(list, -listTop - viewport * .5f);
                SetY(standing, standingFromBottom - height);
                SetY(refresh, refreshFromBottom - height);
                // Measure from the panel edges regardless of the anchors saved in older scenes.
                back.SetInsetAndSizeFromParentEdge(RectTransform.Edge.Right, Mathf.Max(0, backInset.x), backSize);
                back.SetInsetAndSizeFromParentEdge(RectTransform.Edge.Top, Mathf.Max(0, backInset.y), backSize);
                return true;
            }
            finally { fitting = false; }
        }

        public void Select(int index, Texture avatar)
        {
            // The tab buttons already tint the active tab, even without decorative markers.
            if (selected != null)
            {
                for (int i = 0; i < selected.Length; i++)
                {
                    var marker = selected[i];
                    if (marker) marker.SetActive(i == index);
                }
            }
            portrait.texture = avatar;
            portrait.enabled = avatar != null;
            Show(0, 0, false);
        }

        public void Show(long place, long points, bool joined)
        {
            rank.text = joined && place > 0 ? "#" + place : "-";
            score.text = joined ? points.ToString("N0", System.Globalization.CultureInfo.InvariantCulture) + " LP" : "-";
        }
    }
}
