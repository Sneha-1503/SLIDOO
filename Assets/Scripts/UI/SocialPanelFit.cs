using UnityEngine;

namespace Slidoo
{
    // The artwork and touch targets scale together inside the visible canvas.
    [ExecuteAlways, DisallowMultipleComponent, RequireComponent(typeof(RectTransform))]
    public sealed class SocialPanelFit : MonoBehaviour
    {
        [SerializeField, Range(.6f,1)] float width = .97f, height = .95f;
        RectTransform panel, parent;
        Canvas root;
        Rect lastBounds, lastSafe, lastPixels, lastPanel;

        DrivenRectTransformTracker tracker;
        void OnDisable() => tracker.Clear();
        void OnValidate() => lastBounds = default;

        void OnEnable()
        {
            panel = (RectTransform)transform;
            parent = transform.parent as RectTransform;
            if (!parent) return;
            tracker.Add(this, panel, DrivenTransformProperties.Scale | DrivenTransformProperties.AnchoredPosition);
            root = GetComponentInParent<Canvas>()?.rootCanvas;
            Fit();
        }

        void LateUpdate()
        {
            if (parent && (parent.rect != lastBounds || Screen.safeArea != lastSafe ||
                (root && root.pixelRect != lastPixels) || panel.rect != lastPanel)) Fit();
        }

        public void Fit()
        {
            if (!parent || !panel) return;
            lastBounds = parent.rect;
            lastSafe = Screen.safeArea;
            lastPixels = root ? root.pixelRect : default;
            lastPanel = panel.rect;
            Rect area = lastBounds;
            if (root && root.renderMode != RenderMode.WorldSpace && lastSafe.width > 0 && lastSafe.height > 0)
            {
                var camera = root.renderMode == RenderMode.ScreenSpaceOverlay ? null : root.worldCamera;
                if (RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, lastSafe.min, camera, out var min) &&
                    RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, lastSafe.max, camera, out var max))
                {
                    min = Vector2.Max(min, area.min);
                    max = Vector2.Min(max, area.max);
                    if (max.x > min.x && max.y > min.y) area = new Rect(min, max-min);
                }
            }
            if (area.width <= 0 || area.height <= 0 || lastPanel.width <= 0 || lastPanel.height <= 0) return;
            float scale = Mathf.Min(area.width * width / lastPanel.width, area.height * height / lastPanel.height);
            panel.anchoredPosition = area.center - lastBounds.center;
            panel.localScale = new Vector3(scale, scale, 1);
        }
    }
}
