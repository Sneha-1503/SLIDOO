using System;
using System.Linq;
using Slidoo;

static class ChallengeChecks
{
    static int checks;
    static ChallengeConfig config=new ChallengeConfig();
    static GameSaveData Fresh(string day="2026-11-27")
    {
        var s=new GameSaveData();EconomyRules.Initialize(s,new EconomyConfig(),day);ChallengeRules.Refresh(s,day);return s;
    }
    static void Check(bool result,string message){if(!result)throw new Exception(message);checks++;}
    static void Begin(GameSaveData save,int kind,int difficulty=0)
    {
        save.challenges.run=new ChallengeRun{id=Guid.NewGuid().ToString(),kind=kind,difficulty=difficulty,imageIndex=0,repeatMarathon=save.challenges.firstWins[12]};
    }
    static void SuppressMissions(GameSaveData s)
    {
        s.challenges.dailyPaid=new[]{true,true,true};s.challenges.weeklyPaid=new[]{true,true,true,true,true};
        s.challenges.dailyChest=s.challenges.weeklyChest=true;
    }
    static void CheckLP()
    {
        const string week = "2026-11-23", next = "2026-11-30";
        var s = Fresh();
        Check(LeaderboardPoints.MondayMillis(next) - LeaderboardPoints.MondayMillis(week) == 604800000L, "UTC week length");
        Check((LeaderboardPoints.MondayMillis(week)-345600000L)%604800000L==0, "Monday server key");
        var old = s.modes[1].levels[2];
        old.stars=2; old.bestMoves=35; old.bestTime=60;
        s.challenges.firstWins[8]=true;
        s.challenges.bestMoves[8]=12; s.challenges.bestTimes[8]=15;
        Check(LeaderboardPoints.Total(s).lp==65 && LeaderboardPoints.Total(s).moves==47, "Legacy base scores");
        Check(s.leaderboard==null && LeaderboardPoints.Total(s,week).lp==0, "Read does not dirty save or import weekly stars");
        LeaderboardPoints.Level(s,1,2,3,20,40,20,false,week);
        Check(LeaderboardPoints.Total(s).lp==135 && LeaderboardPoints.Total(s,week).lp==110,"Perfect boundary and migration");
        LeaderboardPoints.Level(s,1,2,3,20,39,20,true,week);
        Check(LeaderboardPoints.Total(s,week).millis==40000, "Lower LP cannot steal time tie");
        LeaderboardPoints.Level(s,1,2,3,19,40,20,false,week);
        LeaderboardPoints.Level(s,1,2,3,19,38,20,false,week);
        LeaderboardPoints.Level(s,1,2,3,20,30,20,false,week);
        var best=LeaderboardPoints.Total(s,week);
        Check(best.lp==110 && best.moves==19 && best.millis==38000, "Replay keeps best complete run");
        LeaderboardPoints.Level(s,1,2,1,60,100,20,true,next);
        Check(LeaderboardPoints.Total(s,next).lp==20 && LeaderboardPoints.Total(s).lp==135, "Monday starts independent bests");
        LeaderboardPoints.Level(s,0,1,1,50,15,10,false,"");
        Check(LeaderboardPoints.Total(s,next).lp==20 && LeaderboardPoints.Total(s).lp==165, "Unverified play lifetime only");
        s=Fresh();
        for(int m=0;m<4;m++)
            for(int i=0;i<30;i++) LeaderboardPoints.Level(s,m,i,3,10,20,10,false,week);
        Check(LeaderboardPoints.Total(s).lp==15900 && LeaderboardPoints.Total(s).stars==360,"All normal perfect scores");
        for(int i=0;i<12;i++)
        {
            Begin(s,i/4,i%4);
            string id=s.challenges.run.id;
            Check(ChallengeRules.WinSingle(s,config,id,40,60,false,week),"Challenge LP");
            Check(!ChallengeRules.WinSingle(s,config,id,40,60,false,week),"Duplicate challenge rejected");
        }
        Begin(s,3);
        for(int i=0;i<5;i++)
        {
            var run=s.challenges.run; run.round=i; run.roundFinished=false;
            Check(ChallengeRules.WinRound(s,config,run.id,i,10,5,false,week),"Marathon round");
            Check(LeaderboardPoints.Total(s).lp==(i==4?16810:16610),"Marathon LP only after final round");
        }
        Check(LeaderboardPoints.Total(s,week).lp==16810, "Max weekly score");
    }

    public static int Run()
    {
        CheckLP();
        var s=Fresh();
        Check(ChallengeRules.Monday("2026-11-29")=="2026-11-23","Sunday belongs to preceding Monday");
        Check(ChallengeRules.Monday("2026-11-30")=="2026-11-30","Monday reset");
        var oldIds=(int[])s.challenges.dailyIds.Clone();ChallengeRules.Refresh(s,"2026-11-27");
        Check(oldIds.SequenceEqual(s.challenges.dailyIds),"Mission selection stable within day");
        for(int i=0;i<120;i++)
        {
            string day=new DateTime(2026,1,1).AddDays(i).ToString("yyyy-MM-dd");var data=Fresh(day);
            Check(data.challenges.dailyIds.Distinct().Count()==3,"Three unique daily missions");
            Check(data.challenges.weeklyIds.Distinct().Count()==5,"Five unique weekly missions");
            int total=data.challenges.dailyIds.Sum(id=>ChallengeRules.Daily[id].coins)+20;
            Check(total>=50 && total<=90,"Daily total bounds");
        }
        // Every generated path is legal; Manhattan lower bound equals that path length.
        for(int kind=0;kind<4;kind++)
            for(int difficulty=0;difficulty<(kind==3?5:4);difficulty++)
                for(int seed=1;seed<=40;seed++)
                {
                    var tier=config.Tier((ChallengeKind)kind,kind==3?0:difficulty,kind==3?difficulty:0);
                    var puzzle=ChallengePuzzle.Generate(tier.board,tier.minimum,tier.maximum,seed);
                    Check(puzzle.Validate(tier.board),"Validated optimal solution");
                    Check(puzzle.minimumMoves>=tier.minimum && puzzle.minimumMoves<=tier.maximum,"Target difficulty range");
                    Check(tier.moveLimit==0 || puzzle.minimumMoves<=tier.moveLimit,"Move limit is solvable");
                }
        // All twelve first rewards and global-per-type repeat limits.
        for(int kind=0;kind<3;kind++)
        {
            s=Fresh();SuppressMissions(s);
            for(int difficulty=0;difficulty<4;difficulty++)
            {
                Begin(s,kind,difficulty);string id=s.challenges.run.id;int before=s.coins;
                Check(ChallengeRules.WinSingle(s,config,id,30,50,false),"First win accepted");
                Check(s.coins-before==config.Tier((ChallengeKind)kind,difficulty).reward,"Difficulty-specific first reward");
                Check(!ChallengeRules.WinSingle(s,config,id,30,50,false),"Duplicate win rejected");
            }
            for(int repeat=0;repeat<5;repeat++)
            {
                Begin(s,kind,repeat%4);int before=s.coins;
                ChallengeRules.WinSingle(s,config,s.challenges.run.id,40,60,false);
                Check(s.coins-before==(repeat<3?10:0),"Shared daily repeat cap");
            }
            ChallengeRules.Refresh(s,"2026-11-28");SuppressMissions(s);Begin(s,kind);
            int balance=s.coins;ChallengeRules.WinSingle(s,config,s.challenges.run.id,30,50,false);
            Check(s.coins-balance==10,"New day repeats reset but first reward does not");
        }
        s=Fresh();SuppressMissions(s);Begin(s,3);int original=s.coins;
        for(int round=0;round<3;round++)
        {
            s.challenges.run.round=round;s.challenges.run.roundFinished=false;
            Check(ChallengeRules.WinRound(s,config,s.challenges.run.id,round,30,50,false),"Partial marathon round");
            Check(!ChallengeRules.WinRound(s,config,s.challenges.run.id,round,30,50,false),"Round cannot pay twice");
        }
        Check(s.coins-original==35,"Partial marathon pays 10+10+15 immediately");
        s.challenges.run.active=false;Begin(s,3);
        for(int round=0;round<5;round++)
        {
            s.challenges.run.round=round;s.challenges.run.roundFinished=false;
            ChallengeRules.WinRound(s,config,s.challenges.run.id,round,30,50,false);
        }
        Check(s.coins-original==90,"Retry cannot farm first-time rounds; full first total 90");
        Check(s.challenges.bestMoves[12]==150 && s.challenges.bestTimes[12]==250,"Marathon full-run records");
        for(int repeat=0;repeat<4;repeat++)
        {
            int before=s.coins;Begin(s,3);
            for(int round=0;round<5;round++)
            {
                s.challenges.run.round=round;s.challenges.run.roundFinished=false;
                ChallengeRules.WinRound(s,config,s.challenges.run.id,round,30,50,false);
            }
            Check(s.coins-before==(repeat<3?30:0),"Repeat marathon totals and cap");
        }
        s=Fresh();SuppressMissions(s);s.challenges.firstWins[12]=true;
        for(int i=0;i<5;i++)
        {
            Begin(s,3);int before=s.coins;ChallengeRules.WinRound(s,config,s.challenges.run.id,0,20,30,false);
            Check(s.coins-before==(i<3?3:0),"Partial repeat runs consume a reward slot");s.challenges.run.active=false;
        }
        s=Fresh();int start=s.coins;
        s.rewardLines = null;
        for(int i=0;i<7;i++)
        {
            string day=new DateTime(2026,11,27).AddDays(i).ToString("yyyy-MM-dd");
            Check(ChallengeRules.RecordPlay(s,config,day),"First play grants streak");
            Check(!ChallengeRules.RecordPlay(s,config,day),"Duplicate play does not grant streak");
        }
        Check(s.coins-start==135,"Seven-day streak coin rewards");
        Check(s.rewardLines?.Count == 7 && s.rewardLines[0].StartsWith("Streak day"), "One popup per streak day");
        ChallengeRules.RecordPlay(s,config,"2026-12-05");Check(s.challenges.streakLength==1,"Missed day resets streak");
        Check(!ChallengeRules.RecordPlay(s,config,"2026-12-04"),"Backward clock cannot replay streak");
        s=Fresh();s.challenges.dailyIds=new[]{0,3,7};s.challenges.weeklyIds=new[]{0,5,7,8,9};
        for(int i=0;i<3;i++)ChallengeRules.RecordPuzzle(s,config,0,i==2?20:0,3,false);
        Check(s.challenges.dailyPaid.All(x=>x) && s.challenges.dailyChest,"Daily missions and chest paid");
        Check(s.challenges.weekly.values[(int)MissionMetric.DailySets]==1,"One completed daily set");
        int inventory=s.economy.undoStock+s.economy.previewStock+s.economy.hintStock+s.economy.swapStock+s.economy.fixStock;
        Check(inventory==1,"Daily chest gives one powerup");
        int coins=s.coins;ChallengeRules.RecordPuzzle(s,config,0,0,0,false);
        Check(s.coins==coins,"Daily rewards cannot pay twice");
        for(int i=0;i<13;i++)s.challenges.weekly.values[i]=100;
        ChallengeRules.RecordPuzzle(s,config,0,0,0,true);
        Check(s.challenges.weeklyChest,"Weekly chest granted");
        Check(s.economy.undoStock+s.economy.previewStock+s.economy.hintStock+s.economy.swapStock+s.economy.fixStock==3,"Weekly two powerups");
        coins=s.coins;ChallengeRules.RecordPuzzle(s,config,0,0,0,true);Check(s.coins==coins,"Weekly chest idempotent");
        ChallengeRules.Refresh(s,"2026-11-30");Check(!s.challenges.weeklyChest && s.challenges.weekly.values.All(x=>x==0),"Monday resets weekly progress");
        return checks;
    }
}
