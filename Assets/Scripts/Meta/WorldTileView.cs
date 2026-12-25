using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Slidoo
{
    public sealed class WorldTileView : MonoBehaviour
    {
        public Button button;
        public RawImage art, restoredArt;
        public TMP_Text role;
        public GameObject water;
        public WorldTileInput input;
        Vector2 offset;
        Vector3 scale;
        Color tint, restoredTint;
        bool captured;
        public RectTransform Rect => (RectTransform)transform;
        public RawImage VisibleArt => restoredArt != null && restoredArt.gameObject.activeSelf ? restoredArt : art;
        public void CaptureLayout()
        {
            if (captured) return;
            captured = true; offset = Rect.anchoredPosition; scale = Rect.localScale;
            if (art != null) tint = art.color;
            if (restoredArt != null) restoredTint = restoredArt.color;
        }
        public void RestoreOffset() { Rect.anchoredPosition = offset; Rect.localScale = scale; }
        public void Tint(bool restored)
        {
            var dim = restored ? Color.white : new Color(.66f, .69f, .59f);
            if (art != null) art.color = tint * dim;
            if (restoredArt != null) restoredArt.color = restoredTint * dim;
        }
    }
}
