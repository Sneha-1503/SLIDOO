using System;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
namespace Slidoo
{
    public class ChallengeHubUI : MonoBehaviour
    {
        [SerializeField] private RectTransform panel;
        [SerializeField] private Button closeButton, modesTab, dailyTab, weeklyTab;
        [SerializeField] private GameObject modesPage, dailyPage, weeklyPage;
        [SerializeField] private Button[] difficultyButtons, launchButtons;
        [SerializeField] private TMP_Text[] launchLabels, dailyRows, weeklyRows;
        [SerializeField] private TMP_Text wallet, dailyChest, weeklyChest, streak;
        [SerializeField] private bool fitToScreen=true;
        private int difficulty;
        private void Start()
        {
            closeButton.onClick.AddListener(()=>UIManager.Instance.HideChallenges());
            modesTab.onClick.AddListener(()=>Page(0));dailyTab.onClick.AddListener(()=>Page(1));weeklyTab.onClick.AddListener(()=>Page(2));
            for(int i=0;i<difficultyButtons.Length;i++){int index=i;difficultyButtons[i].onClick.AddListener(()=>{difficulty=index;Refresh();});}
            for(int i=0;i<launchButtons.Length;i++){var kind=(ChallengeKind)i;launchButtons[i].onClick.AddListener(()=>ChallengeRuntime.Instance.StartChallenge(kind,difficulty));}
        }
        private void OnEnable()
        {
            if(SaveManager.Instance==null)return;
            SaveManager.Instance.RefreshDaily();SaveManager.Instance.OnDataSaved+=Refresh;Page(0);Refresh();
        }
        private void OnDisable(){if(SaveManager.Instance!=null)SaveManager.Instance.OnDataSaved-=Refresh;}
        private void LateUpdate()
        {
            if(!fitToScreen)return;var size=((RectTransform)transform).rect.size;
            panel.localScale=Vector3.one*Mathf.Min(size.x*.94f/panel.rect.width,size.y*.94f/panel.rect.height);
        }
        private void Page(int index){modesPage.SetActive(index==0);dailyPage.SetActive(index==1);weeklyPage.SetActive(index==2);}
        private void Refresh()
        {
            var save=SaveManager.Instance;var c=save.Data.challenges;var config=save.ChallengeConfig;
            wallet.text=$"Coins {HudNumber.Format(save.Data.coins)}     Gems {save.Data.gems}";
            for(int i=0;i<4;i++)difficultyButtons[i].interactable=i!=difficulty;
            string[] names={"Time Rush","Move Master","Memory Master"};
            for(int i=0;i<3;i++)
            {
                var t=config.Tier((ChallengeKind)i,difficulty);
                int coins=!c.firstWins[i*4+difficulty]?t.reward:c.repeats[i]<config.dailyRepeatLimit?config.repeatCoins:0;
                string limits=i==0?$"{t.seconds}s":i==1?$"{t.moveLimit} moves":$"Preview {t.previewSeconds}s | Hidden {t.hiddenPercent}%";
                launchLabels[i].text=$"{names[i]} - {ModeConfig.ModeNames[difficulty]}\n{t.board}x{t.board} | {limits} | Reward {coins} coins\nValidated solution {t.minimum}-{t.maximum} moves";
            }
            launchLabels[3].text="Puzzle Marathon\n5 rounds | 3 lives | First full run 90 coins\nRepeat full run 30 coins; completed rounds pay immediately";
            Rows(dailyRows,ChallengeRules.Daily,c.dailyIds,c.daily,c.dailyPaid);
            Rows(weeklyRows,ChallengeRules.Weekly,c.weeklyIds,c.weekly,c.weeklyPaid);
            dailyChest.text="Daily Treasure: 20 coins + 1 power-up\n"+(c.dailyChest?"Awarded!":"Complete all 3 missions. Rewards are automatic.")+"\nResets at midnight (device date).";
            weeklyChest.text="Weekly Mega Chest: 80 coins + 2 gems + 2 power-ups\n"+(c.weeklyChest?"Awarded!":"Complete all 5 missions. Rewards are automatic.")+"\nResets every Monday.";
            var text=new StringBuilder("7-day play streak: ");
            text.Append(c.streakDay==SaveManager.Today?$"Day {c.streakLength} rewarded":"Make a move today to earn your streak reward");
            text.Append("\n10 / 10 / 15 / 15 / 20 / 25 / 40 coins\nDay 7: +1 gem. Missing a day resets the streak.");streak.text=text.ToString();
        }
        private static void Rows(TMP_Text[] rows,MissionDefinition[] definitions,int[] ids,MissionStats stats,bool[] paid)
        {
            for(int i=0;i<rows.Length;i++)
            {
                var mission=definitions[ids[i]];int value=Math.Min(mission.target,stats.values[(int)mission.metric]);
                rows[i].text=$"{mission.name}  |  {mission.coins} coins\n{Objective(mission.metric)}: {value}/{mission.target}"+(paid[i]?"  - Earned":"");
            }
        }
        private static string Objective(MissionMetric metric)
        {
            switch(metric)
            {
                case MissionMetric.Puzzles:return "Puzzles solved";case MissionMetric.TimeWins:return "Time Rush wins";
                case MissionMetric.MoveWins:return "Move Master wins";case MissionMetric.MemoryWins:return "Memory Master wins";
                case MissionMetric.Perfect:return "Solved without power-ups";case MissionMetric.Stars:return "Campaign stars collected";
                case MissionMetric.Hard:return "Hard puzzles solved";case MissionMetric.Themes:return "Different image themes";
                case MissionMetric.MarathonRounds:return "Marathon rounds cleared";case MissionMetric.MarathonWins:return "Full marathons cleared";
                case MissionMetric.Master:return "Master puzzles solved";case MissionMetric.DailySets:return "Days with all daily missions done";
                default:return "Special challenges won";
            }
        }
    }
}
