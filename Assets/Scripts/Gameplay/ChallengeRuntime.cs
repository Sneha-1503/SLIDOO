using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Slidoo
{
    public class ChallengeRuntime : MonoBehaviour
    {
        public static ChallengeRuntime Instance { get; private set; }
        [SerializeField] private GameplayUI gameplay;
        [SerializeField] private GameObject resultPopup;
        [SerializeField] private RectTransform resultPanel;
        [SerializeField] private TMP_Text resultTitle, resultDetails, actionLabel, status;
        [SerializeField] private Button actionButton, menuButton;
        public bool Active { get; private set; }
        public bool Preparing => Active && !ready && !waiting && !wonPending;
        public ChallengeTier Tier { get; private set; }
        public ChallengeKind Kind { get; private set; }
        public int Difficulty { get; private set; }
        private bool ready,waiting,wonPending,won;
        private double deadline,previewDeadline;
        private float finishTime;
        private ChallengeRun run;
        private ChallengeConfig Config => SaveManager.Instance.ChallengeConfig;
        private static double Now => DateTime.UtcNow.Ticks / (double)TimeSpan.TicksPerSecond;
        public string Title => Kind==ChallengeKind.Marathon ? $"Marathon {run.round+1}/5" : Kind==ChallengeKind.TimeRush ? "Time Rush" : Kind==ChallengeKind.MoveMaster ? "Move Master" : "Memory Master";
        private void Awake() { Instance=this; }
        private void Start()
        {
            actionButton.onClick.AddListener(Continue);
            menuButton.onClick.AddListener(ReturnToHub);
        }
        public bool AllowsPowerup(Powerup type)
        {
            if(!Active)return true;
            if(!ready || waiting)return false;
            if(type==Powerup.Swap || type==Powerup.Fix)return false;
            return type!=Powerup.Preview || Tier.previewSeconds==0;
        }
        public void StartChallenge(ChallengeKind kind,int difficulty)
        {
            Exit();
            SaveManager.Instance.RefreshDaily();
            var seed=UnityEngine.Random.Range(1,int.MaxValue);
            run=new ChallengeRun { id=Guid.NewGuid().ToString("N"), kind=(int)kind,difficulty=difficulty,seed=seed,
                imageIndex=seed%30,repeatMarathon=SaveManager.Instance.Data.challenges.firstWins[12] };
            if(!SaveManager.Instance.Transact(save=>{save.challenges.run=run;return true;}))return;
            Kind=kind;Difficulty=difficulty;Active=true;
            StartCoroutine(BeginRound());
        }
        private IEnumerator BeginRound()
        {
            ready=false;waiting=false;wonPending=false;won=false;resultPopup.SetActive(false);
            run=SaveManager.Instance.Data.challenges.run;
            Tier=Config.Tier(Kind,Difficulty,run.round);
            ChallengePuzzle puzzle;
            try {puzzle=ChallengePuzzle.Generate(Tier.board,Tier.minimum,Tier.maximum,run.seed);}
            catch(Exception exception) {Debug.LogException(exception);Exit();yield break;}
            var texture=Resources.Load<Texture2D>(CollectionProgress.ImagePath(run.imageIndex));
            if(texture==null){Debug.LogError("Challenge image missing.");Exit();yield break;}
            UIManager.Instance.ShowScreen(UIScreen.Gameplay);
            GameManager.Instance.StartLevel((GameMode)Difficulty,run.imageIndex);
            GameManager.Instance.PauseGame();
            yield return null;
            BoardManager.Instance.BuildBoard(Tier.board,texture);
            BoardManager.Instance.ApplyChallengePuzzle(puzzle);
            gameplay.SetPreviewTexture(texture);gameplay.ResetUI();
            if(Tier.previewSeconds>0)
            {
                gameplay.ShowChallengeReference(true);
                previewDeadline=Now+Tier.previewSeconds;
                while(Now<previewDeadline)yield return null;
                gameplay.ShowChallengeReference(false);
            }
            var hidden=new bool[Tier.board*Tier.board-1];
            var random=new System.Random(run.seed);var ids=new int[hidden.Length];for(int i=0;i<ids.Length;i++)ids[i]=i;
            for(int i=ids.Length-1;i>0;i--){int j=random.Next(i+1);int temp=ids[i];ids[i]=ids[j];ids[j]=temp;}
            int hiddenCount=Mathf.CeilToInt(hidden.Length*Tier.hiddenPercent/100f);
            for(int i=0;i<hiddenCount;i++)hidden[ids[i]]=true;
            BoardManager.Instance.SetHiddenTiles(hidden);
            ready=true;deadline=Tier.seconds>0?Now+Tier.seconds:0;
            GameManager.Instance.ResumeGame();
        }
        private void Update()
        {
            if(!Active)return;
            if(ready && !waiting && Tier.seconds>0 && Now>=deadline) Fail("Time is up.");
        }
        private void LateUpdate()
        {
            if(resultPopup != null && resultPopup.activeSelf && resultPanel != null)
            {
                var size=((RectTransform)resultPopup.transform).rect.size;
                resultPanel.localScale=Vector3.one*Mathf.Min(size.x*.94f/resultPanel.rect.width,size.y*.94f/resultPanel.rect.height);
            }
            if(!Active) { if(status!=null)status.text="";return; }
            if(Tier==null)return;
            string lives=Kind==ChallengeKind.Marathon?$"Lives {run.lives}/3  ":"";
            string limit=Tier.moveLimit>0?$"Moves {GameManager.Instance.MoveCount}/{Tier.moveLimit}":"";
            status.text=Preparing ? $"Memorize the image: {Math.Max(0,Math.Ceiling(previewDeadline-Now))}s"
                : lives+limit+(Tier.previewSeconds>0 ? "  Memory: reference hidden" : "");
            float seconds=Tier.seconds>0?(float)Math.Max(0,deadline-Now):GameManager.Instance.ElapsedTime;
            gameplay.ShowChallengeHud(Title,seconds);
        }
        public void OnBoardMove(bool solved)
        {
            if(!Active || !ready || waiting)return;
            if(Tier.seconds>0 && Now>=deadline) {Fail("Time is up.");return;}
            if(Tier.moveLimit>0 && GameManager.Instance.MoveCount>Tier.moveLimit){Fail("Move limit exceeded.");return;}
            if(solved)
            {
                finishTime=Tier.seconds>0?(float)(Tier.seconds-Math.Max(0,deadline-Now)):GameManager.Instance.ElapsedTime;
                ready=false;wonPending=true;
            }
            else if(Tier.moveLimit>0 && GameManager.Instance.MoveCount>=Tier.moveLimit)Fail("No moves remaining.");
        }
        public void Complete()
        {
            if(!Active || !wonPending || waiting)return;
            SaveManager.Instance.RefreshDaily();
            int before=SaveManager.Instance.Data.coins;
            int moves=GameManager.Instance.MoveCount;
            bool success=SaveManager.Instance.Transact(save=>Kind==ChallengeKind.Marathon
                ?ChallengeRules.WinRound(save,Config,run.id,run.round,moves,finishTime,GameManager.Instance.UsedPowerup)
                :ChallengeRules.WinSingle(save,Config,run.id,moves,finishTime,GameManager.Instance.UsedPowerup));
            if(!success){ShowResult(false,"Result could not be saved.","Try again after checking storage.");return;}
            run=SaveManager.Instance.Data.challenges.run;
            int reward=SaveManager.Instance.Data.coins-before;
            ShowResult(true,Kind==ChallengeKind.Marathon && run.round<4?"Round complete!":"Challenge complete!",
                $"{moves} moves   {finishTime:0.0}s\n+{reward} coins (including earned missions)\n"+
                (Kind==ChallengeKind.Marathon?$"Round {run.round+1}/5  |  Lives {run.lives}/3":"Personal record saved."));
        }
        private void Fail(string reason)
        {
            if(!Active || waiting || wonPending)return;
            ready=false;
            if(Kind==ChallengeKind.Marathon)
                SaveManager.Instance.Transact(save=>{var r=save.challenges.run;if(r==null || !r.active || r.id!=run.id)return false;r.totalMoves+=GameManager.Instance.MoveCount;r.totalTime+=GameManager.Instance.ElapsedTime;r.lives--;if(r.lives<=0)r.active=false;return true;});
            else SaveManager.Instance.Transact(save=>{if(save.challenges.run==null)return false;save.challenges.run.active=false;return true;});
            run=SaveManager.Instance.Data.challenges.run;
            ShowResult(false,Kind==ChallengeKind.Marathon && run.lives<=0?"Marathon ended":"Challenge failed",
                reason+"\nNo coins for this failed round."+(Kind==ChallengeKind.Marathon?"\nCompleted-round coins are already saved.":""));
        }
        private void ShowResult(bool success,string title,string details)
        {
            won=success;waiting=true;ready=false;wonPending=false;
            GameManager.Instance.EndSession();gameplay.ShowChallengeReference(false);
            UIManager.Instance.HideAllPopups();
            resultTitle.text=title;resultDetails.text=details;
            actionLabel.text=Kind==ChallengeKind.Marathon && run.lives>0 && (!success || run.round<4)
                ?(success?"Next round":"Retry round"):"Play again";
            resultPopup.SetActive(true);resultPopup.transform.SetAsLastSibling();
        }
        private void Continue()
        {
            if(!Active)return;
            if(Kind!=ChallengeKind.Marathon || run.lives<=0 || (won && run.round==4)) {StartChallenge(Kind,Difficulty);return;}
            bool advance=won;
            SaveManager.Instance.Transact(save=>
            {
                var r=save.challenges.run;if(r==null || !r.active)return false;
                if(advance)r.round++;r.roundFinished=false;r.seed=UnityEngine.Random.Range(1,int.MaxValue);r.imageIndex=r.seed%30;return true;
            });
            StopAllCoroutines();StartCoroutine(BeginRound());
        }
        public void Restart()
        {
            if(!Active)return;
            if(Preparing){StopAllCoroutines();gameplay.ShowChallengeReference(false);}
            Fail("Round restarted.");
        }
        public void ReturnToHub()
        {
            Exit();UIManager.Instance.ShowScreen(UIScreen.MainMenu);UIManager.Instance.ShowChallenges();
        }
        public void Exit()
        {
            if(!Active)return;
            Active=false;ready=false;waiting=false;wonPending=false;StopAllCoroutines();
            gameplay.ShowChallengeReference(false);resultPopup.SetActive(false);
            BoardManager.Instance.SetHiddenTiles(null);GameManager.Instance.EndSession();
            if(SaveManager.Instance.Data.challenges.run?.active==true)
                SaveManager.Instance.Transact(save=>{save.challenges.run.active=false;return true;});
        }
    }
}
