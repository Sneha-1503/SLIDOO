using System;
using System.Collections.Generic;

namespace Slidoo
{
    public enum ChallengeKind { TimeRush, MoveMaster, MemoryMaster, Marathon }
    public enum MissionMetric { Puzzles, TimeWins, MoveWins, MemoryWins, Perfect, Stars, Hard, Themes, MarathonRounds, MarathonWins, Master, DailySets, SpecialWins }

    [Serializable]
    public class ChallengeTier
    {
        public int board, minimum, maximum, seconds, moveLimit, previewSeconds, hiddenPercent, reward;
        public ChallengeTier(int b,int lo,int hi,int time,int moves,int preview,int hidden,int coins)
        { board=b; minimum=lo; maximum=hi; seconds=time; moveLimit=moves; previewSeconds=preview; hiddenPercent=hidden; reward=coins; }
    }
    [Serializable]
    public class ChallengeConfig
    {
        public ChallengeTier[] timeRush = {
            new ChallengeTier(4,15,25,120,0,0,0,10), new ChallengeTier(4,30,40,100,0,0,0,20),
            new ChallengeTier(5,50,65,150,0,0,0,30), new ChallengeTier(6,70,85,180,0,0,0,50) };
        public ChallengeTier[] moveMaster = {
            new ChallengeTier(4,20,25,0,35,0,0,10), new ChallengeTier(4,35,40,0,50,0,0,20),
            new ChallengeTier(5,60,70,0,80,0,0,35), new ChallengeTier(6,75,80,0,90,0,0,60) };
        public ChallengeTier[] memoryMaster = {
            new ChallengeTier(4,15,25,0,0,20,0,10), new ChallengeTier(4,30,40,0,0,15,0,25),
            new ChallengeTier(5,50,65,0,0,10,25,40), new ChallengeTier(6,70,85,0,0,5,50,60) };
        public ChallengeTier[] marathon = {
            new ChallengeTier(4,20,25,0,0,0,0,10), new ChallengeTier(4,20,25,120,0,0,0,10),
            new ChallengeTier(5,60,70,0,80,0,0,15), new ChallengeTier(5,50,65,0,0,10,25,15),
            new ChallengeTier(6,75,80,180,90,0,0,20) };
        public int repeatCoins=10, dailyRepeatLimit=3, marathonBonus=20;
        public int[] marathonRepeatRounds={3,3,5,5,7};
        public int marathonRepeatBonus=7;
        public int[] streakCoins={10,10,15,15,20,25,40};
        // Editable theme IDs, one per fixed image; initial groups are Collection A and B.
        public int[] imageThemes={0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,1,1,1,1,1,1,1,1,1,1,1,1,1,1,1};
        public ChallengeTier Tier(ChallengeKind kind,int difficulty,int round=0)
        {
            return kind==ChallengeKind.Marathon ? marathon[round] : kind==ChallengeKind.TimeRush ? timeRush[difficulty]
                : kind==ChallengeKind.MoveMaster ? moveMaster[difficulty] : memoryMaster[difficulty];
        }
    }
    [Serializable]
    public class MissionStats
    {
        public int[] values=new int[13];
        public List<int> themes=new List<int>();
        public void Add(MissionMetric metric,int amount=1) { values[(int)metric]+=amount; }
    }
    [Serializable]
    public class ChallengeRun
    {
        public string id;
        public int kind, difficulty, round, lives=3, seed, imageIndex;
        public int totalMoves;
        public float totalTime;
        public bool active=true, repeatMarathon, rewardSlotChecked, rewardSlot, roundFinished;
    }
    [Serializable]
    public class ChallengeSave
    {
        public string day="", week="", streakDay="";
        public int streakLength;
        public bool[] firstWins=new bool[13];
        public bool[] firstMarathonRounds=new bool[5];
        public int[] repeats=new int[4];
        public int[] dailyIds=new int[0], weeklyIds=new int[0];
        public bool[] dailyPaid=new bool[3], weeklyPaid=new bool[5];
        public bool dailyChest, weeklyChest;
        public MissionStats daily=new MissionStats(), weekly=new MissionStats();
        public ChallengeRun run;
        public int[] bestMoves=new int[13];
        public float[] bestTimes=new float[13];
    }
    public class MissionDefinition
    {
        public string name; public MissionMetric metric; public int target, coins;
        public MissionDefinition(string n,MissionMetric m,int t,int c) {name=n;metric=m;target=t;coins=c;}
    }
}
