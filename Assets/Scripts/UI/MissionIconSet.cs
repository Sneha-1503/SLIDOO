using UnityEngine;
using UnityEngine.UI;

namespace Slidoo
{
    [DisallowMultipleComponent]
    public sealed class MissionIconSet : MonoBehaviour
    {
        [System.Serializable]
        public class Entry
        {
            public string mission;
            public Sprite sprite;
        }

        [Tooltip("Change a mission's sprite here. The icon follows the mission when the list rotates.")]
        public Entry[] missions;
        [Tooltip("The Image on each card supplies its edit-mode and offline preview.")]
        public Image[] slots;

        public void Show(int slot, string mission)
        {
            if (slots == null || slot >= slots.Length || !slots[slot]) return;
            Sprite sprite = null;
            if (mission != null && missions != null)
                foreach (var entry in missions)
                    if (entry != null && entry.mission == mission)
                    {
                        sprite = entry.sprite;
                        break;
                    }
            slots[slot].overrideSprite = sprite;
        }
    }
}
