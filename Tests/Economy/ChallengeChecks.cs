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
    public static int Run()
    {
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
        for(int i=0;i<7;i++)
        {
            string day=new DateTime(2026,11,27).AddDays(i).ToString("yyyy-MM-dd");
            Check(ChallengeRules.RecordPlay(s,config,day),"First play grants streak");
            Check(!ChallengeRules.RecordPlay(s,config,day),"Duplicate play does not grant streak");
        }
        Check(s.coins-start==135,"Seven-day streak coin rewards");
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
