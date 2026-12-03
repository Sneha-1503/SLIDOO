using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace Slidoo
{
    [ExecuteAlways]
    public class PuzzleBoardLayout : MonoBehaviour
    {
        [SerializeField] private RectTransform frame;
        [SerializeField] private RectTransform board;
        [SerializeField, Range(.5f, .95f)] private float boardFraction = .79f;
        [SerializeField, Min(0)] private float outerPadding = 12f;
        [SerializeField] private Vector2 boardOffset;
        [Header("Available screen area")]
        [SerializeField, Range(0, .4f)] private float topReservedFraction = .25f;
        [SerializeField, Range(0, .4f)] private float bottomReservedFraction = .12f;
        [SerializeField, Range(0, .15f)] private float sideMarginFraction = .025f;
        [Header("Gameplay HUD spacing")]
        [SerializeField] private bool reserveHudSpace = true;
        [SerializeField, Range(.28f, .4f)] private float hudTopReserve = .34f;
        [SerializeField, Range(.18f, .3f)] private float hudBottomReserve = .23f;
        [Header("Tablet layout")]
        [SerializeField] private bool expandBoardOnTablets = true;
        [SerializeField, Range(.6f, .9f)] private float tabletAspectThreshold = .65f;
        [SerializeField, Range(.2f, .34f)] private float tabletTopReserve = .265f;
        [SerializeField, Range(.8f, .91f)] private float tabletLevelHeight = .855f;
        [SerializeField, Range(.5f, 1f)] private float levelBannerScale = .85f;
        [SerializeField, Range(0f, .04f)] private float levelBannerRaise = .018f;

        private void OnEnable() => Refresh();
        private void LateUpdate() => Refresh();

        public void Refresh()
        {
            if (frame == null) frame = transform.Find("BoardFrame") as RectTransform;
            if (board == null) board = transform.Find("BoardContainer") as RectTransform;
            if (frame == null || board == null) return;
            // Reserve a proportion of the screen rather than fixed canvas units.
            // Fixed offsets left very little board height on shorter devices.
            var areaRect = (RectTransform)transform;
            float bottom = reserveHudSpace ? Mathf.Max(bottomReservedFraction, hudBottomReserve) : bottomReservedFraction;
            float top = reserveHudSpace ? Mathf.Max(topReservedFraction, hudTopReserve) : topReservedFraction;
            var root = transform.parent as RectTransform;
            bool tablet = expandBoardOnTablets && root != null && root.rect.height > 0
                && root.rect.width / root.rect.height >= tabletAspectThreshold;
            if (tablet && reserveHudSpace) top = Mathf.Max(topReservedFraction, tabletTopReserve);
            areaRect.anchorMin = new Vector2(sideMarginFraction, bottom);
            areaRect.anchorMax = new Vector2(1 - sideMarginFraction, 1 - top);
            areaRect.offsetMin = Vector2.zero;
            areaRect.offsetMax = Vector2.zero;
            var area = areaRect.rect;
            float size = Mathf.Max(0, Mathf.Min(area.width, area.height) - outerPadding * 2);
            SetSquare(frame, size, Vector2.zero);
            SetSquare(board, size * boardFraction, boardOffset * size);
            var image = frame.GetComponent<Image>();
            if (image != null) image.preserveAspect = true;
            if (reserveHudSpace) LayoutHud(top, bottom, tablet);
        }

        private void LayoutHud(float top, float bottom, bool tablet)
        {
            var root = transform.parent as RectTransform;
            if (root == null) return;
            foreach (var rect in root.GetComponentsInChildren<RectTransform>(true))
            {
                float y, height;
                bool status = false;
                if (rect.name == "level_no")
                {
                    y = (tablet ? tabletLevelHeight : 1 - top + .045f) + levelBannerRaise;
                    height = .06f;
                    rect.localScale = Vector3.one * levelBannerScale;
                }
                else if (rect.name == "ChallengeStatus") { y = bottom - .035f; height = .055f; status = true; }
                else if (rect.name == "PowerupStatus") { y = bottom - .095f; height = .05f; status = true; }
                else continue;
                // Use gameplay coordinates even when the level banner is nested under HUD.
                rect.position = root.TransformPoint(new Vector3(root.rect.center.x, root.rect.yMin + root.rect.height * y, 0));
                if (!status) continue;
                rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, root.rect.width * .86f);
                rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, root.rect.height * height);
                var text = rect.GetComponent<TMP_Text>();
                if (text == null) continue;
                text.alignment = TextAlignmentOptions.Center;
                text.textWrappingMode = TextWrappingModes.Normal;
                text.enableAutoSizing = true;
                text.fontSizeMin = 16;
                text.fontSizeMax = 30;
                text.overflowMode = TextOverflowModes.Ellipsis;
                text.raycastTarget = false;
            }
        }

        private static void SetSquare(RectTransform rect, float size, Vector2 offset)
        {
            rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f);
            rect.pivot = new Vector2(.5f, .5f);
            rect.sizeDelta = new Vector2(size, size);
            rect.anchoredPosition = offset;
        }
    }
}
