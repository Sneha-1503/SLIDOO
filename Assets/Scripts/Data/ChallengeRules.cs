using System;
using System.Globalization;
using System.Linq;

namespace Slidoo
{
    public static class ChallengeRules
    {
        public static readonly MissionDefinition[] Daily = {
            new MissionDefinition("Daily Solver",MissionMetric.Puzzles,3,10), new MissionDefinition("Speed Runner",MissionMetric.TimeWins,1,15),
            new MissionDefinition("Smart Slider",MissionMetric.MoveWins,1,15), new MissionDefinition("Perfect Player",MissionMetric.Perfect,1,10),
            new MissionDefinition("Memory Genius",MissionMetric.MemoryWins,1,15), new MissionDefinition("Star Collector",MissionMetric.Stars,6,10),
            new MissionDefinition("Hard Hero",MissionMetric.Hard,1,20), new MissionDefinition("Theme Explorer",MissionMetric.Themes,2,10),
            new MissionDefinition("Speed Expert",MissionMetric.TimeWins,2,25), new MissionDefinition("Marathon Starter",MissionMetric.MarathonRounds,3,25) };
        public static readonly MissionDefinition[] Weekly = {
            new MissionDefinition("Puzzle Champion",MissionMetric.Puzzles,20,30), new MissionDefinition("Speed Champion",MissionMetric.TimeWins,5,40),
            new MissionDefinition("Move Genius",MissionMetric.MoveWins,5,40), new MissionDefinition("Memory King",MissionMetric.MemoryWins,5,40),
            new MissionDefinition("Marathon Hero",MissionMetric.MarathonWins,1,50), new MissionDefinition("Star Hunter",MissionMetric.Stars,30,25),
            new MissionDefinition("Master Solver",MissionMetric.Master,5,60), new MissionDefinition("Consistent Player",MissionMetric.DailySets,5,50),
            new MissionDefinition("Perfect Week",MissionMetric.Perfect,10,35), new MissionDefinition("Challenge Expert",MissionMetric.SpecialWins,10,60) };
        public static string Monday(string day)
        {
            var date=DateTime.ParseExact(day,"yyyy-MM-dd",CultureInfo.InvariantCulture);
            return date.AddDays(-((int)date.DayOfWeek+6)%7).ToString("yyyy-MM-dd",CultureInfo.InvariantCulture);
        }
        public static void Refresh(GameSaveData save,string today)
        {
            if(save.challenges==null) save.challenges=new ChallengeSave();
            var c=save.challenges;
            if(string.CompareOrdinal(today,c.day)>0)
            {
                c.day=today; c.repeats=new int[4]; c.daily=new MissionStats(); c.dailyIds=Pick(today,3);
                c.dailyPaid=new bool[3];c.dailyChest=false;
            }
            string week=Monday(today);
            if(string.CompareOrdinal(week,c.week)>0)
            {
                c.week=week;c.weekly=new MissionStats();c.weeklyIds=Pick(week+"week",5);
                c.weeklyPaid=new bool[5];c.weeklyChest=false;
            }
        }
        private static int Seed(string value)
        {
            unchecked { int seed=17; foreach(char c in value) seed=seed*31+c; return seed & int.MaxValue; }
        }
        private static int[] Pick(string key,int count)
        {
            var ids=Enumerable.Range(0,10).ToArray();var random=new Random(Seed(key));
            for(int i=9;i>0;i--) {int j=random.Next(i+1);int temp=ids[i];ids[i]=ids[j];ids[j]=temp;}
            // Daily coin total is 50–90 including the chest: disallow the sole 25+25+20 combination.
            if(count==3 && ids.Take(3).Sum(id=>Daily[id].coins)>70)
            { int j=Array.FindIndex(ids,3,id=>Daily[id].coins<=15); int temp=ids[2];ids[2]=ids[j];ids[j]=temp; }
            return ids.Take(count).ToArray();
        }
        public static bool RecordPlay(GameSaveData save,ChallengeConfig config,string today)
        {
            Refresh(save,today);var c=save.challenges;
            if(string.CompareOrdinal(today,c.streakDay)<=0) return false;
            bool consecutive=c.streakDay.Length>0 && DateTime.ParseExact(c.streakDay,"yyyy-MM-dd",CultureInfo.InvariantCulture).AddDays(1).ToString("yyyy-MM-dd")==today;
            c.streakLength=consecutive ? c.streakLength%7+1 : 1;c.streakDay=today;
            save.coins+=config.streakCoins[c.streakLength-1];if(c.streakLength==7) save.gems++;
            return true;
        }
        public static void RecordPuzzle(GameSaveData save,ChallengeConfig config,int difficulty,int image,int stars,bool usedPowerup,int special=-1,bool marathonRound=false,bool marathonWin=false)
        {
            var c=save.challenges;
            foreach(var stats in new[]{c.daily,c.weekly})
            {
                stats.Add(MissionMetric.Puzzles);stats.Add(MissionMetric.Stars,stars);
                if(!usedPowerup)stats.Add(MissionMetric.Perfect);
                if(difficulty==2)stats.Add(MissionMetric.Hard);
                if(difficulty==3)stats.Add(MissionMetric.Master);
                int theme=config.imageThemes[image];
                if(!stats.themes.Contains(theme))stats.themes.Add(theme);
                stats.values[(int)MissionMetric.Themes]=stats.themes.Count;
                if(special==0)stats.Add(MissionMetric.TimeWins);
                if(special==1)stats.Add(MissionMetric.MoveWins);
                if(special==2)stats.Add(MissionMetric.MemoryWins);
                if(special>=0 || marathonWin)stats.Add(MissionMetric.SpecialWins);
                if(marathonRound)stats.Add(MissionMetric.MarathonRounds);
                if(marathonWin)stats.Add(MissionMetric.MarathonWins);
            }
            GrantMissions(save);
        }
        private static void GrantMissions(GameSaveData save)
        {
            var c=save.challenges;
            for(int i=0;i<c.dailyIds.Length;i++)
            {
                var m=Daily[c.dailyIds[i]];
                if(!c.dailyPaid[i] && c.daily.values[(int)m.metric]>=m.target) { c.dailyPaid[i]=true;save.coins+=m.coins; }
            }
            if(!c.dailyChest && c.dailyPaid.All(x=>x))
            {
                c.dailyChest=true;save.coins+=20;GrantPowerup(save,Seed(c.day)%5);
                c.weekly.Add(MissionMetric.DailySets);
            }
            for(int i=0;i<c.weeklyIds.Length;i++)
            {
                var m=Weekly[c.weeklyIds[i]];
                if(!c.weeklyPaid[i] && c.weekly.values[(int)m.metric]>=m.target) { c.weeklyPaid[i]=true;save.coins+=m.coins; }
            }
            if(!c.weeklyChest && c.weeklyPaid.All(x=>x))
            {
                c.weeklyChest=true;save.coins+=80;save.gems+=2;
                GrantPowerup(save,Seed(c.week)%5);GrantPowerup(save,(Seed(c.week)+1)%5);
            }
        }
        private static void GrantPowerup(GameSaveData save,int type)
        {
            switch(type) {case 0:save.economy.undoStock++;break;case 1:save.economy.previewStock++;break;case 2:save.economy.hintStock++;break;case 3:save.economy.swapStock++;break;case 4:save.economy.fixStock++;break;}
        }
        public static bool WinSingle(GameSaveData save,ChallengeConfig config,string runId,int moves,float time,bool usedPowerup)
        {
            var c=save.challenges;var r=c.run;
            if(r==null || !r.active || r.id!=runId || r.kind<0 || r.kind>2)return false;
            int key=r.kind*4+r.difficulty;int reward=0;
            if(!c.firstWins[key]) {c.firstWins[key]=true;reward=config.Tier((ChallengeKind)r.kind,r.difficulty).reward;}
            else if(c.repeats[r.kind]<config.dailyRepeatLimit) {c.repeats[r.kind]++;reward=config.repeatCoins;}
            save.coins+=reward;r.active=false;
            RecordBest(c,key,moves,time);
            RecordPuzzle(save,config,r.difficulty,r.imageIndex,0,usedPowerup,r.kind);
            return true;
        }
        public static bool WinRound(GameSaveData save,ChallengeConfig config,string runId,int round,int moves,float time,bool usedPowerup)
        {
            var c=save.challenges;var r=c.run;
            if(r==null || !r.active || r.id!=runId || r.kind!=3 || r.round!=round || r.roundFinished)return false;
            int reward=0;
            if(!r.repeatMarathon)
            {
                if(!c.firstMarathonRounds[round]) {c.firstMarathonRounds[round]=true;reward=config.marathon[round].reward;}
                if(round==4 && !c.firstWins[12]) {c.firstWins[12]=true;reward+=config.marathonBonus;}
            }
            else
            {
                if(!r.rewardSlotChecked) {r.rewardSlotChecked=true;r.rewardSlot=c.repeats[3]<config.dailyRepeatLimit;if(r.rewardSlot)c.repeats[3]++;}
                if(r.rewardSlot)reward=config.marathonRepeatRounds[round]+(round==4?config.marathonRepeatBonus:0);
            }
            save.coins+=reward;r.roundFinished=true;r.totalMoves+=moves;r.totalTime+=time;
            if(round==4){r.active=false;RecordBest(c,12,r.totalMoves,r.totalTime);}
            int difficulty=round<2?1:round<4?2:3;
            RecordPuzzle(save,config,difficulty,r.imageIndex,0,usedPowerup,-1,true,round==4);
            return true;
        }
        private static void RecordBest(ChallengeSave c,int key,int moves,float time)
        {
            if(c.bestMoves[key]==0 || moves<c.bestMoves[key])c.bestMoves[key]=moves;
            if(c.bestTimes[key]==0 || time<c.bestTimes[key])c.bestTimes[key]=time;
        }
    }
}
