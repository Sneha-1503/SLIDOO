using UnityEngine;
using UnityEngine.EventSystems;

namespace Slidoo
{
    // Keep the panel's authored RectTransform and all child offsets in design units.
    [ExecuteAlways, DisallowMultipleComponent, RequireComponent(typeof(RectTransform))]
    public sealed class ProfilePanelFit : UIBehaviour
    {
        [SerializeField, Range(.5f, 1f)] private float maxWidth = .97f;
        [SerializeField, Range(.5f, 1f)] private float maxHeight = .94f;
        private DrivenRectTransformTracker tracker;

        protected override void OnEnable()
        {
            base.OnEnable();
            tracker.Add(this, (RectTransform)transform, DrivenTransformProperties.Scale);
            Fit();
        }

        protected override void OnDisable()
        {
            tracker.Clear();
            base.OnDisable();
        }

        protected override void OnRectTransformDimensionsChange() => Fit();

#if UNITY_EDITOR
        protected override void OnValidate()
        {
            base.OnValidate();
            UnityEditor.EditorApplication.delayCall += RefreshPreview;
        }

        private void RefreshPreview()
        {
            if (this) Fit();
        }
#endif

        internal void Fit()
        {
            if (!isActiveAndEnabled || !(transform.parent is RectTransform parent)) return;
            if (TryGetComponent<LeaderboardView>(out var leaderboard) && leaderboard.Fit(parent, maxWidth, maxHeight)) return;
            var panel = (RectTransform)transform;
            Vector2 size = panel.rect.size;
            Vector2 available = parent.rect.size;
            if (size.x <= 0 || size.y <= 0 || available.x <= 0 || available.y <= 0) return;
            float scale = Mathf.Min(available.x * maxWidth / size.x, available.y * maxHeight / size.y);
            Vector3 target = new Vector3(scale, scale, 1);
            if (panel.localScale != target) panel.localScale = target;
        }
    }
}
