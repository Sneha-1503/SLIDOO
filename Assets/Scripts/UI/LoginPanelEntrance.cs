using UnityEngine;

namespace Slidoo
{
    [DisallowMultipleComponent, RequireComponent(typeof(CanvasGroup))]
    public sealed class LoginPanelEntrance : MonoBehaviour
    {
        [SerializeField] private RectTransform panel, googleButton, guestButton;
        [Header("Board entrance")]
        [SerializeField, Range(.2f, 1.5f)] private float duration = .65f;
        [SerializeField, Range(0, 400)] private float rise = 180;
        [SerializeField, Range(0, 3)] private float bounce = 1.45f;
        [SerializeField, Range(-8, 8)] private float tilt = -2.5f;
        [Header("Button reveal")]
        [SerializeField, Range(.1f, .6f)] private float buttonDuration = .32f;
        [SerializeField, Range(0, .4f)] private float stagger = .09f;

        private CanvasGroup group;
        private Vector2 origin;
        private Quaternion rotation;
        private Vector3 googleScale, guestScale;
        private float started, alpha;
        private bool running, interactable;

        private void OnEnable() => Play();

        [ContextMenu("Preview Entrance (Play Mode)")]
        private void Play()
        {
            if (!Application.isPlaying || !isActiveAndEnabled) return;
            Restore();
            if (!panel || !googleButton || !guestButton ||
                SaveManager.Instance?.Data?.worldMeta?.reducedMotion == true) return;

            group = GetComponent<CanvasGroup>();
            alpha = group.alpha;
            interactable = group.interactable;
            group.interactable = false;
            origin = panel.anchoredPosition;
            rotation = panel.localRotation;
            googleScale = googleButton.localScale;
            guestScale = guestButton.localScale;
            started = Time.unscaledTime;
            running = true;
            Update();
        }

        private float Pop(float t)
        {
            float u = 1 - Mathf.Clamp01(t);
            return 1 + u * u * (bounce - (bounce + 1) * u);
        }

        private void Update()
        {
            if (!running) return;
            float elapsed = Time.unscaledTime - started;
            float buttons = elapsed - duration * .54f;
            if (elapsed >= duration && buttons >= stagger + buttonDuration)
            {
                Restore();
                return;
            }
            float t = elapsed / duration;
            group.alpha = alpha * Mathf.SmoothStep(0, 1, t * 2.4f);
            // ProfilePanelFit owns the responsive scale, even during rotation.
            panel.anchoredPosition = origin + Vector2.down * (rise * (1 - Pop(t)));
            panel.localRotation = rotation * Quaternion.Euler(0, 0, tilt * (1 - Pop(t)));
            googleButton.localScale = googleScale * Pop(buttons / buttonDuration);
            guestButton.localScale = guestScale * Pop((buttons - stagger) / buttonDuration);
        }

        private void OnDisable() => Restore();

        private void Restore()
        {
            if (!running) return;
            running = false;
            group.alpha = alpha;
            group.interactable = interactable;
            panel.anchoredPosition = origin;
            panel.localRotation = rotation;
            googleButton.localScale = googleScale;
            guestButton.localScale = guestScale;
        }
    }
}
