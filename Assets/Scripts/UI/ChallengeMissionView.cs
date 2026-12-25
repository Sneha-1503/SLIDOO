using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Slidoo
{
    [Serializable]
    public sealed class ChallengeMissionView
    {
        public TMP_Text title, objective, count, reward;
        public Image coin, fill, card;
        public Color complete = new Color(.83f, 1f, .65f);
        public Color active = Color.white;

        public void Show(string name, string goal, int progress, int target, int coins, bool collected)
        {
            bool ready = target > 0;
            title.text = name;
            objective.text = goal;
            count.text = ready ? $"{progress} / {target}" : "";
            reward.text = collected ? "Done" : ready ? "+" + coins : "";
            coin.enabled = ready && !collected;
            reward.alignment = collected ? TextAlignmentOptions.Center : TextAlignmentOptions.MidlineRight;
            reward.color = collected ? new Color(.13f,.36f,.04f) : new Color(.38f,.16f,.015f);
            card.color = collected ? complete : active;
            fill.rectTransform.anchorMax = new Vector2(ready ? Mathf.Clamp01((float)progress/target) : 0, 1);
        }
    }

    // Runs once on the existing editable card hierarchy. Older scenes can also open in a player.
    internal static class ChallengePanelDesign
    {
        static readonly Color Ink = new Color(.27f,.105f,.035f);
        static void Place(Transform node,float x,float y,float w,float h,bool top=false)
        {
            var r=(RectTransform)node;
            r.anchorMin=r.anchorMax=new Vector2(.5f,top?1:.5f);
            r.pivot=Vector2.one*.5f;
            r.localScale=Vector3.one;
            r.sizeDelta=new Vector2(w,h);
            r.anchoredPosition=new Vector2(x,y);
        }

        static TMP_Text Label(Transform parent,string name,float x,float y,float w,float h,float size,bool center=false)
        {
            var child=parent.Find(name);
            if(!child)
            {
                child=new GameObject(name,typeof(RectTransform),typeof(TextMeshProUGUI)).transform;
                child.SetParent(parent,false);
            }
            Place(child,x,y,w,h);
            var t=child.GetComponent<TMP_Text>();
            var font=Resources.Load<TMP_FontAsset>("Fonts & Materials/Roboto-Bold SDF") ?? TMP_Settings.defaultFontAsset;
            if(font){t.font=font;t.fontSharedMaterial=font.material;}
            t.color=Ink;
            t.fontStyle=FontStyles.Normal;
            t.characterSpacing=0;
            t.margin=Vector4.zero;
            t.alignment=center?TextAlignmentOptions.Center:TextAlignmentOptions.MidlineLeft;
            t.textWrappingMode=TextWrappingModes.NoWrap;
            t.overflowMode=TextOverflowModes.Truncate;
            t.enableAutoSizing=true;
            t.fontSizeMin=size*.72f;
            t.fontSizeMax=t.fontSize=size;
            t.raycastTarget=false;
            return t;
        }

        public static void Play(Transform page, Button[] launches, Button help)
        {
            for(int i=0;i<launches.Length;i++)
            {
                var card=launches[i].transform.parent;
                Place(card,0,179-i*219,862,240);
                Place(card.Find("Illustration"),-327,0,136,135);
                Label(card,"Title",-24,52,444,56,44);
                var details=Label(card,"Details",-24,-7,444,64,33);
                details.textWrappingMode=TextWrappingModes.Normal;
                details.color=new Color(.44f,.23f,.1f);
                Place(card.Find("Reward Coin"),-223,-58,47,47);
                Label(card,"Reward Amount",-117,-58,145,48,38);
                Place(launches[i].transform,296,0,187,107);
                Label(launches[i].transform,"Label",0,0,143,65,40,true).text="Play";
            }
            Place(help.transform,0,-639,390,89);
            Label(help.transform,"Label",0,0,300,65,36,true).text="How to play";
        }

        public static ChallengeMissionView[] Missions(Transform page,TMP_Text[] rows,TMP_Text chest,bool weekly)
        {
            var scroll=page.Find("Scroll").GetComponent<ScrollRect>();
            var content=scroll.content;
            var views=new ChallengeMissionView[rows.Length];
            Label(page,"Reset",0,347,800,56,34,true).text=weekly?"5 missions   |   Resets Monday":"3 missions   |   Resets daily";
            Place(scroll.transform,0,-43,864,714);
            scroll.vertical=true;
            scroll.inertia=true;
            scroll.decelerationRate=.1f;
            scroll.movementType=ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity=55;
            content.anchorMin=content.anchorMax=content.pivot=new Vector2(.5f,1);
            content.sizeDelta=new Vector2(864,rows.Length*238);
            content.anchoredPosition=Vector2.zero;
            for(int i=0;i<rows.Length;i++)
            {
                var card=rows[i].transform.parent;
                Place(card,0,-119-i*238,856,267,true);
                var track=card.Find("Progress Track");
                Place(track,-77,-57,550,27);
                track.GetComponent<Image>().color=new Color(.7f,.44f,.22f,.43f);
                var fill=track.Find("Fill").GetComponent<Image>();
                fill.color=new Color(.27f,.65f,.07f);
                fill.rectTransform.anchorMin=Vector2.zero;
                fill.rectTransform.offsetMin=fill.rectTransform.offsetMax=Vector2.zero;
                var icon=card.Find("Reward Icon").GetComponent<Image>();
                Place(icon.transform,230,40,61,61);
                var view=views[i]=new ChallengeMissionView {
                    title=Label(card,"Progress Text",-80,53,545,60,45),
                    objective=Label(card,"Objective",-80,0,545,46,34),
                    count=Label(card,"Count",285,-56,175,54,36,true),
                    reward=Label(card,"Coins",289,40,153,62,42),
                    card=card.GetComponent<Image>(),coin=icon,fill=fill
                };
                view.objective.color=new Color(.45f,.23f,.09f);
                view.Show("Mission "+(i+1),"Complete the objective",0,1,10,false);
            }
            var treasure=chest.transform.parent;
            treasure.SetParent(page,false);
            Place(treasure,0,weekly?-531:-513,850,weekly?270:248);
            treasure.GetComponent<Image>().color=new Color(1,.88f,.51f);
            Place(treasure.Find("Treasure Image"),-288,0,148,148);
            var reward=Label(treasure,"Reward",76,0,585,163,35,true);
            reward.textWrappingMode=TextWrappingModes.Normal;
            reward.text=weekly?"Weekly treasure\n80 coins + 2 power-ups":"Daily treasure\n20 coins + 1 power-up";
            if(!weekly)Label(page,"Streak",0,-648,772,55,32,true);
            return views;
        }
    }
}
