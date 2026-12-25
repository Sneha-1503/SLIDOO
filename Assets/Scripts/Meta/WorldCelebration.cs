using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Slidoo
{
    public sealed class WorldCelebration : MonoBehaviour
    {
        GameObject fireworks;
        RawImage[] glowing;
        Color[] baseColors;
        public void Play(RawImage[] tiles, bool finale) { Stop(); StartCoroutine(Glow((RawImage[])tiles.Clone())); if (finale) StartCoroutine(Fireworks()); }
        public void Stop()
        {
            StopAllCoroutines(); RestoreColors();
            if (fireworks != null) { fireworks.SetActive(false); Destroy(fireworks); }
        }
        void RestoreColors()
        {
            if (glowing != null) for (int i = 0; i < glowing.Length; i++) if (glowing[i] != null) glowing[i].color = baseColors[i];
            glowing = null; baseColors = null;
        }
        IEnumerator Fireworks()
        {
            fireworks = new GameObject("World fireworks", typeof(RectTransform));
            fireworks.transform.SetParent(transform, false);
            var area = (RectTransform)fireworks.transform; area.anchorMin = Vector2.zero; area.anchorMax = Vector2.one; area.offsetMin = area.offsetMax = Vector2.zero;
            var dots = new Image[48]; var positions = new Vector2[48];
            for (int i = 0; i < dots.Length; i++)
            {
                var go = new GameObject("Spark", typeof(RectTransform), typeof(Image)); go.transform.SetParent(area, false);
                dots[i] = go.GetComponent<Image>(); dots[i].raycastTarget = false;
                dots[i].rectTransform.sizeDelta = new Vector2(8, 8);
                float angle = i % 16 * Mathf.PI * 2 / 16;
                positions[i] = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            }
            for (float t = 0; t < 4; t += Time.unscaledDeltaTime)
            {
                for (int i = 0; i < dots.Length; i++)
                {
                    int group = i / 16; float age = Mathf.Repeat(t - group * .38f, 1.4f);
                    dots[i].rectTransform.anchoredPosition = new Vector2((group - 1) * 280, 550 - group * 80) + positions[i] * age * 140 + Vector2.down * age * age * 25;
                    dots[i].color = new Color(group == 2 ? .5f : 1, group == 0 ? .85f : .5f, group == 1 ? .7f : .4f, 1 - age / 1.4f);
                }
                yield return null;
            }
            if (fireworks != null) { fireworks.SetActive(false); Destroy(fireworks); }
        }
        IEnumerator Glow(RawImage[] tiles)
        {
            var original = new Color[tiles.Length];
            for (int i = 0; i < tiles.Length; i++) if (tiles[i] != null) original[i] = tiles[i].color;
            glowing = tiles; baseColors = original;
            for (float t = 0; t < 4; t += Time.unscaledDeltaTime)
            {
                for (int i = 0; i < tiles.Length; i++) if (tiles[i] != null)
                {
                    float v = Mathf.Max(0, Mathf.Sin((t - i * .08f) * 4)) * .2f;
                    tiles[i].color = Color.Lerp(original[i], new Color(1, .94f, .8f), v);
                }
                yield return null;
            }
            RestoreColors();
        }
        void OnDisable() { Stop(); }
    }
}
