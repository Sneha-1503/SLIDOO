using UnityEngine;
using UnityEngine.UI;

namespace Slidoo
{
    public class GameplayCosmetics : MonoBehaviour
    {
        [SerializeField] private Image boardFrame;
        [SerializeField] private Image background;
        [SerializeField] private Sprite[] frames;
        [SerializeField] private Sprite[] backgrounds;
        [SerializeField] private Sprite defaultFrame;
        [SerializeField] private Sprite defaultBackground;

        private void OnEnable()
        {
            if (SaveManager.Instance == null) return;
            SaveManager.Instance.OnDataSaved += Apply;
            Apply();
        }

        private void OnDisable()
        {
            if (SaveManager.Instance != null) SaveManager.Instance.OnDataSaved -= Apply;
        }

        private void Apply()
        {
            var state = SaveManager.Instance.Data.economy;
            if (boardFrame != null)
                boardFrame.sprite = state.equippedFrame >= 0 && state.equippedFrame < frames.Length
                    ? frames[state.equippedFrame] : defaultFrame;
            if (background != null)
                background.sprite = state.equippedBackground >= 0 && state.equippedBackground < backgrounds.Length
                    ? backgrounds[state.equippedBackground] : defaultBackground;
        }
    }
}
