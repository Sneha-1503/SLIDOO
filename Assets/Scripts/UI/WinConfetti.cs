using UnityEngine;
using UnityEngine.UI;

namespace Slidoo
{
    // UI-space particles work on overlay canvases, including while gameplay is paused.
    public class WinConfetti : MonoBehaviour
    {
        private class Piece
        {
            public RectTransform rect;
            public Image image;
            public Vector2 velocity;
            public float spin, age, delay;
        }
        private static Sprite[] defaults;
        private Piece[] pieces;
        private float duration;
        private RectTransform area;

        public static void Play(Transform parent, Sprite[] sprites, int count, float seconds)
        {
            var previous = parent.Find("Win Confetti (Runtime)");
            if (previous != null) { previous.gameObject.SetActive(false); Destroy(previous.gameObject); }
            if (sprites == null || sprites.Length == 0)
            {
                if (defaults == null)
                {
                    var textures = Resources.LoadAll<Texture2D>("WinConfetti");
                    defaults = new Sprite[textures.Length];
                    for (int i = 0; i < textures.Length; i++)
                        defaults[i] = Sprite.Create(textures[i], new Rect(0, 0, textures[i].width, textures[i].height), Vector2.one * .5f);
                }
                sprites = defaults;
            }
            if (sprites.Length == 0) return;
            var go = new GameObject("Win Confetti (Runtime)", typeof(RectTransform), typeof(RectMask2D), typeof(WinConfetti));
            go.transform.SetParent(parent, false);
            var effect = go.GetComponent<WinConfetti>();
            effect.area = (RectTransform)go.transform;
            effect.area.anchorMin = Vector2.zero; effect.area.anchorMax = Vector2.one;
            effect.area.offsetMin = effect.area.offsetMax = Vector2.zero;
            Canvas.ForceUpdateCanvases();
            effect.duration = Mathf.Clamp(seconds, 1, 10);
            effect.pieces = new Piece[Mathf.Clamp(count, 10, 120)];
            float width = effect.area.rect.width, height = effect.area.rect.height;
            for (int i = 0; i < effect.pieces.Length; i++)
            {
                var child = new GameObject("Confetti", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                child.transform.SetParent(go.transform, false);
                var image = child.GetComponent<Image>();
                image.sprite = sprites[Random.Range(0, sprites.Length)];
                image.raycastTarget = false; image.preserveAspect = true;
                var rect = (RectTransform)child.transform;
                float size = width * Random.Range(.018f, .04f);
                rect.sizeDelta = Vector2.one * size;
                bool left = i % 2 == 0;
                rect.anchoredPosition = new Vector2(width * (left ? -.46f : .46f), -height * .12f);
                rect.localEulerAngles = new Vector3(0, 0, Random.Range(0, 360));
                image.enabled = false;
                effect.pieces[i] = new Piece { rect = rect, image = image,
                    velocity = new Vector2(width * Random.Range(.12f, .48f) * (left ? 1 : -1), height * Random.Range(.45f, .8f)),
                    spin = Random.Range(-260f, 260f), delay = Random.Range(0f, .55f) };
            }
        }

        private void Update()
        {
            if (pieces == null) return;
            bool alive = false;
            foreach (var p in pieces)
            {
                p.age += Time.unscaledDeltaTime;
                float age = p.age - p.delay;
                if (age < 0) { alive = true; continue; }
                if (age > duration) { p.image.enabled = false; continue; }
                alive = true; p.image.enabled = true;
                float dt = Time.unscaledDeltaTime;
                p.velocity.y -= area.rect.height * .48f * dt;
                p.rect.anchoredPosition += p.velocity * dt;
                p.rect.Rotate(0, 0, p.spin * dt);
                p.rect.localScale = new Vector3(.4f + .6f * Mathf.Abs(Mathf.Cos(age * 5)), 1, 1);
                p.image.color = new Color(1, 1, 1, Mathf.Clamp01((duration - age) / .7f));
            }
            if (!alive) Destroy(gameObject);
        }

        private void OnDisable() { Destroy(gameObject); }
    }
}
