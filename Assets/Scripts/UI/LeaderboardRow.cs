using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;

namespace Slidoo
{
    public sealed class LeaderboardRow : MonoBehaviour
    {
        public Image plate, medal;
        public Sprite normal, personal;
        public Sprite[] podium, medals;
        public RawImage portrait;
        public TMP_Text rank, playerName, points;
        public GameObject you;
        public Button invite;
        public LayoutElement layout;
        [Min(40)] public float podiumHeight = 102, regularHeight = 82;

        [SerializeField, Min(1)] private float designWidth = 836;

        // Pin the points and action to the right. Give the remaining width to the name.
        private void PinRight(RectTransform item)
        {
            if (!item || item.anchorMin.x != 0 || item.anchorMax.x != 0) return;
            var position = item.anchoredPosition;
            item.anchorMin = new Vector2(1, item.anchorMin.y);
            item.anchorMax = new Vector2(1, item.anchorMax.y);
            item.anchoredPosition = position - Vector2.right * designWidth;
        }

        private void FitColumns()
        {
            PinRight(transform.Find("Score Star") as RectTransform);
            PinRight(points.rectTransform);
            PinRight((RectTransform)invite.transform);
            PinRight((RectTransform)you.transform);
            var label = playerName.rectTransform;
            if (label.anchorMax.x != 0) return;
            var left = label.offsetMin;
            var right = label.offsetMax;
            label.anchorMax = new Vector2(1, label.anchorMax.y);
            label.offsetMin = left;
            label.offsetMax = right - Vector2.right * designWidth;
        }

        public void Bind(int place, string displayName, long lp, Texture avatar, bool mine, UnityAction addFriend)
        {
            FitColumns();
            bool winner = place >= 1 && place <= 3;
            layout.preferredHeight = winner ? podiumHeight : regularHeight;
            plate.sprite = winner ? podium[place-1] : mine ? personal : normal;
            medal.enabled = winner;
            if (winner) medal.sprite = medals[place-1];
            rank.text = place.ToString();
            playerName.richText = false;
            playerName.text = string.IsNullOrWhiteSpace(displayName) ? "Player" : displayName;
            points.text = lp.ToString("N0", System.Globalization.CultureInfo.InvariantCulture) + " LP";
            portrait.texture = avatar;
            portrait.enabled = avatar != null;
            you.SetActive(mine);
            invite.gameObject.SetActive(!mine && addFriend != null);
            if (!mine && addFriend != null) invite.onClick.AddListener(addFriend);
        }
    }
}
