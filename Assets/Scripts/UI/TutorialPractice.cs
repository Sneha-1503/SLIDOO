using UnityEngine;
using UnityEngine.EventSystems;
using TMPro;
using UnityEngine.UI;

namespace Slidoo
{
    // A practice puzzle only. Never forwards practice input to the live board.
    public sealed class TutorialPractice : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IDragHandler
    {
        public RectTransform[] tiles;
        public RectTransform hand, highlight, gap;
        public GameObject success, instructions;
        public TMP_Text heading;
        public Button back;
        public GameObject tools;
        public string swipeTitle = "Slide the tile";
        public string tapTitle = "Tap the tile";
        public string dragTitle = "Swap two tiles";
        public string toolsTitle = "Power-ups";
        [Range(1,4)] public float loopSeconds = 2.2f;

        ControlType control;
        Vector2[] homes;
        Vector2 start, end, press;
        int pointer;
        bool tracking, moving, solved, still;
        float clock;
        Vector2 from;
        RectTransform tile => tiles[7];
        bool dragging => control == ControlType.Drag;

        public void Page(ControlType mode, bool boosters, GameObject guide, bool reduced)
        {
            if (homes == null)
            {
                homes = new Vector2[tiles.Length];
                for (int i=0; i<tiles.Length; i++) homes[i] = tiles[i].anchoredPosition;
                homes[7] = gap.anchoredPosition;
            }
            control = mode;
            still = reduced;
            heading.text = boosters ? toolsTitle : dragging ? dragTitle : mode == ControlType.Tap ? tapTitle : swipeTitle;
            back.gameObject.SetActive(boosters);
            tools.SetActive(boosters);
            gameObject.SetActive(!boosters);
            success.SetActive(false);
            instructions = guide;
            tracking = moving = solved = false;
            if (boosters) return;
            start = dragging ? homes[6] : homes[8];
            end = homes[7];
            tiles[6].anchoredPosition = dragging ? end : homes[6];
            tile.anchoredPosition = highlight.anchoredPosition = start;
            tile.SetAsLastSibling();
            highlight.SetAsLastSibling();
            hand.SetAsLastSibling();
            tiles[8].gameObject.SetActive(false);
            hand.gameObject.SetActive(true);
            highlight.gameObject.SetActive(true);
            clock = Time.unscaledTime;
            Guide(0);
        }

        void Guide(float phase)
        {
            float travel = control == ControlType.Tap ? 0 : Mathf.SmoothStep(0,1,Mathf.InverseLerp(.24f,.63f,phase));
            float down = Mathf.SmoothStep(0,1,Mathf.InverseLerp(.05f,.22f,phase));
            float lift = Mathf.SmoothStep(0,1,Mathf.InverseLerp(.67f,.96f,phase));
            hand.anchoredPosition = Vector2.Lerp(start,end,travel*(1-lift)) + new Vector2(9,-53);
            hand.localScale = Vector3.one * (1-.2f*down*(1-lift));
        }

        void Update()
        {
            if (solved || tracking) return;
            float age = Time.unscaledTime - clock;
            if (!moving)
            {
                if (!still) Guide(Mathf.Repeat(age / Mathf.Max(1,loopSeconds),1));
                return;
            }
            float t = still ? 1 : Mathf.SmoothStep(0,1,age/.24f);
            tile.anchoredPosition = Vector2.Lerp(from,end,t);
            if (dragging) tiles[6].anchoredPosition = Vector2.Lerp(end,start,t);
            if (t < 1) return;
            moving = false;
            solved = true;
            tiles[8].gameObject.SetActive(true);
            instructions.SetActive(false);
            success.SetActive(true);
        }

        bool Local(PointerEventData e,out Vector2 pos) =>
            RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform,e.position,e.pressEventCamera,out pos);

        public void OnPointerDown(PointerEventData e)
        {
            if (tracking || solved || moving || !Local(e,out var p) || !tile.rect.Contains(p-start)) return;
            tracking = true;
            pointer = e.pointerId;
            press = p;
            hand.gameObject.SetActive(false);
        }

        public void OnDrag(PointerEventData e)
        {
            if (!tracking || e.pointerId != pointer || !dragging || !Local(e,out var p)) return;
            tile.anchoredPosition = start + Vector2.ClampMagnitude(p-press,Vector2.Distance(start,end)*1.25f);
        }

        public void OnPointerUp(PointerEventData e)
        {
            if (!tracking || e.pointerId != pointer) return;
            tracking = false;
            bool valid = Local(e,out var p);
            var delta = p - press;
            valid &= dragging ? tile.rect.Contains(p-end) : control == ControlType.Tap ?
                delta.magnitude < 35 : -delta.x > Mathf.Max(25,Mathf.Abs(delta.y));
            clock = Time.unscaledTime;
            if (!valid)
            {
                tile.anchoredPosition = start;
                hand.gameObject.SetActive(true);
                Guide(0);
                return;
            }
            from = tile.anchoredPosition;
            highlight.gameObject.SetActive(false);
            moving = true;
        }
    }
}
