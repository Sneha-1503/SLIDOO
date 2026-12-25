using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Slidoo
{
    public sealed class WorldMetaLayout : MonoBehaviour
    {
        public RectTransform safeArea, panel;
        public LagoonMotion lagoon;
        public TMP_Text heading, subtitle;
        public Button back, close, mapPlay;
        public GameObject mapPage;
        public WorldMapCard[] cards;
        public Image[] projectStars;
        public WorldIslandView[] islands;
        public bool fitToSafeArea = true;
        public Vector2 fitPadding = new Vector2(20, 30);
    }

    [Serializable]
    public sealed class WorldMapCard
    {
        public Button button;
        public RawImage art;
        public GameObject lockIcon;
        public Image[] stars;
        public TMP_Text title, detail;
    }
}
