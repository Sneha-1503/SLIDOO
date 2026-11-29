using System;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Slidoo
{
    public class DailyStreakPopupUI : MonoBehaviour
    {
        [SerializeField] private RectTransform panel;
        [SerializeField] private Button closeButton, playButton;
        [SerializeField] private TMP_Text status;
        [SerializeField] private TMP_Text[] dayLabels;
        [SerializeField] private Image[] dayCards;
        [SerializeField] private Color earnedColor=new Color(.2f,.45f,.12f);
        [SerializeField] private Color todayColor=new Color(.85f,.5f,.08f);
        [SerializeField] private Color upcomingColor=new Color(.3f,.14f,.05f);
        [SerializeField] private bool fitToScreen=true;
        private void Start()
        {
            closeButton.onClick.AddListener(()=>UIManager.Instance.HideDailyStreak());
            playButton.onClick.AddListener(()=>{UIManager.Instance.HideDailyStreak();UIManager.Instance.ShowScreen(UIScreen.ModeSelect);});
        }
        private void OnEnable()
        {
            if(SaveManager.Instance==null)return;
            SaveManager.Instance.RefreshDaily();SaveManager.Instance.OnDataSaved+=Refresh;Refresh();
        }
        private void OnDisable(){if(SaveManager.Instance!=null)SaveManager.Instance.OnDataSaved-=Refresh;}
        private void LateUpdate()
        {
            if(!fitToScreen)return;var size=((RectTransform)transform).rect.size;
            panel.localScale=Vector3.one*Mathf.Min(size.x*.94f/panel.rect.width,size.y*.94f/panel.rect.height);
        }
        private void Refresh()
        {
            var save=SaveManager.Instance;var c=save.Data.challenges;
            bool earned=string.CompareOrdinal(c.streakDay,SaveManager.Today)>=0;
            bool yesterday=DateTime.TryParseExact(c.streakDay,"yyyy-MM-dd",CultureInfo.InvariantCulture,DateTimeStyles.None,out var previous)
                && previous.AddDays(1).ToString("yyyy-MM-dd")==SaveManager.Today;
            int completed=earned?c.streakLength:yesterday && c.streakLength<7?c.streakLength:0;
            int next=earned?-1:completed;
            for(int i=0;i<7;i++)
            {
                dayLabels[i].text=$"Day {i+1}   {save.ChallengeConfig.streakCoins[i]} coins"+(i==6?" + 1 gem":"")
                    +(i<completed?"   Earned":i==next?"   Today":"");
                dayCards[i].color=i<completed?earnedColor:i==next?todayColor:upcomingColor;
            }
            status.text=earned?"Today's reward is saved. Come back tomorrow!"
                :"Play any puzzle and make one move to earn \n today's reward. Winning is not required.";
        }
    }
}
