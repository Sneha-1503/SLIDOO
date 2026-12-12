using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Slidoo
{
	public class ChallengeRuntime : MonoBehaviour
	{
		[SerializeField]
		private GameplayUI gameplay;

		[SerializeField]
		private GameObject resultPopup;

		[SerializeField]
		private RectTransform resultPanel;

		[SerializeField]
		private TMP_Text resultTitle;

		[SerializeField]
		private TMP_Text resultDetails;

		[SerializeField]
		private TMP_Text actionLabel;

		[SerializeField]
		private TMP_Text status;

		[SerializeField]
		private Button actionButton;

		[SerializeField]
		private Button menuButton;

		private bool ready;

		private bool waiting;

		private bool wonPending;

		private bool won;

		private double deadline;

		private double previewDeadline;

		private float finishTime;

		private ChallengeRun run;

		public static ChallengeRuntime Instance { get; private set; }

		public bool Active { get; private set; }

		public bool Preparing
		{
			get
			{
				if (Active && !ready && !waiting)
				{
					return !wonPending;
				}
				return false;
			}
		}

		public ChallengeTier Tier { get; private set; }

		public ChallengeKind Kind { get; private set; }

		public int Difficulty { get; private set; }

		private ChallengeConfig Config => SaveManager.Instance.ChallengeConfig;

		private static double Now => (double)DateTime.UtcNow.Ticks / 10000000.0;

		public string Title
		{
			get
			{
				if (Kind != ChallengeKind.Marathon)
				{
					if (Kind != ChallengeKind.TimeRush)
					{
						if (Kind != ChallengeKind.MoveMaster)
						{
							return "Memory Master";
						}
						return "Move Master";
					}
					return "Time Rush";
				}
				return $"Marathon {run.round + 1}/5";
			}
		}

		private void Awake()
		{
			Instance = this;
		}

		private void Start()
		{
			actionButton.onClick.AddListener(Continue);
			menuButton.onClick.AddListener(ReturnToHub);
		}

		public bool AllowsPowerup(Powerup type)
		{
			if (!Active)
			{
				return true;
			}
			if (!ready || waiting)
			{
				return false;
			}
			switch (type)
			{
			case Powerup.Swap:
			case Powerup.Fix:
				return false;
			case Powerup.Preview:
				return Tier.previewSeconds == 0;
			default:
				return true;
			}
		}

		public void StartChallenge(ChallengeKind kind, int difficulty)
		{
			Exit();
			SaveManager.Instance.RefreshDaily();
			int num = UnityEngine.Random.Range(1, int.MaxValue);
			run = new ChallengeRun
			{
				id = Guid.NewGuid().ToString("N"),
				kind = (int)kind,
				difficulty = difficulty,
				seed = num,
				imageIndex = num % 30,
				repeatMarathon = SaveManager.Instance.Data.challenges.firstWins[12]
			};
			if (SaveManager.Instance.Transact(delegate(GameSaveData save)
			{
				save.challenges.run = run;
				return true;
			}))
			{
				Kind = kind;
				Difficulty = difficulty;
				Active = true;
				StartCoroutine(BeginRound());
			}
		}

		private IEnumerator BeginRound()
		{
			ready = false;
			waiting = false;
			wonPending = false;
			won = false;
			resultPopup.SetActive(value: false);
			run = SaveManager.Instance.Data.challenges.run;
			Tier = Config.Tier(Kind, Difficulty, run.round);
			ChallengePuzzle puzzle;
			try
			{
				puzzle = ChallengePuzzle.Generate(Tier.board, Tier.minimum, Tier.maximum, run.seed);
			}
			catch (Exception exception)
			{
				Debug.LogException(exception);
				Exit();
				yield break;
			}
			Texture2D texture = Resources.Load<Texture2D>(CollectionProgress.ImagePath(run.imageIndex));
			if (texture == null)
			{
				Debug.LogError("Challenge image missing.");
				Exit();
				yield break;
			}
			UIManager.Instance.ShowScreen(UIScreen.Gameplay);
			GameManager.Instance.StartLevel((GameMode)Difficulty, run.imageIndex);
			GameManager.Instance.PauseGame();
			yield return null;
			BoardManager.Instance.BuildBoard(Tier.board, texture);
			BoardManager.Instance.ApplyChallengePuzzle(puzzle);
			gameplay.SetPreviewTexture(texture);
			gameplay.ResetUI();
			if (Tier.previewSeconds > 0)
			{
				gameplay.ShowChallengeReference(show: true);
				previewDeadline = Now + (double)Tier.previewSeconds;
				while (Now < previewDeadline)
				{
					yield return null;
				}
				gameplay.ShowChallengeReference(show: false);
			}
			bool[] array = new bool[Tier.board * Tier.board - 1];
			System.Random random = new System.Random(run.seed);
			int[] array2 = new int[array.Length];
			for (int i = 0; i < array2.Length; i++)
			{
				array2[i] = i;
			}
			for (int num = array2.Length - 1; num > 0; num--)
			{
				int num2 = random.Next(num + 1);
				int num3 = array2[num];
				array2[num] = array2[num2];
				array2[num2] = num3;
			}
			int num4 = Mathf.CeilToInt((float)(array.Length * Tier.hiddenPercent) / 100f);
			for (int j = 0; j < num4; j++)
			{
				array[array2[j]] = true;
			}
			BoardManager.Instance.SetHiddenTiles(array);
			ready = true;
			deadline = ((Tier.seconds > 0) ? (Now + (double)Tier.seconds) : 0.0);
			GameManager.Instance.ResumeGame();
		}

		private void Update()
		{
			if (Active && ready && !waiting && Tier.seconds > 0 && Now >= deadline)
			{
				Fail("Time is up.");
			}
		}

		private void LateUpdate()
		{
			if (resultPopup != null && resultPopup.activeSelf && resultPanel != null)
			{
				Vector2 size = ((RectTransform)resultPopup.transform).rect.size;
				resultPanel.localScale = Vector3.one * Mathf.Min(size.x * 0.94f / resultPanel.rect.width, size.y * 0.94f / resultPanel.rect.height);
			}
			if (!Active)
			{
				if (status != null)
				{
					status.text = "";
				}
			}
			else if (Tier != null)
			{
				string text = ((Kind == ChallengeKind.Marathon) ? $"Lives {run.lives}/3  " : "");
				string text2 = ((Tier.moveLimit > 0) ? $"Moves {GameManager.Instance.MoveCount}/{Tier.moveLimit}" : "");
				status.text = (Preparing ? $"Memorize the image: {Math.Max(0.0, Math.Ceiling(previewDeadline - Now))}s" : (text + text2 + ((Tier.previewSeconds > 0) ? "  Memory: reference hidden" : "")));
				float seconds = ((Tier.seconds > 0) ? ((float)Math.Max(0.0, deadline - Now)) : GameManager.Instance.ElapsedTime);
				gameplay.ShowChallengeHud(Title, seconds);
			}
		}

		public void OnBoardMove(bool solved)
		{
			if (Active && ready && !waiting)
			{
				if (Tier.seconds > 0 && Now >= deadline)
				{
					Fail("Time is up.");
				}
				else if (Tier.moveLimit > 0 && GameManager.Instance.MoveCount > Tier.moveLimit)
				{
					Fail("Move limit exceeded.");
				}
				else if (solved)
				{
					finishTime = ((Tier.seconds > 0) ? ((float)((double)Tier.seconds - Math.Max(0.0, deadline - Now))) : GameManager.Instance.ElapsedTime);
					ready = false;
					wonPending = true;
				}
				else if (Tier.moveLimit > 0 && GameManager.Instance.MoveCount >= Tier.moveLimit)
				{
					Fail("No moves remaining.");
				}
			}
		}

		public void Complete()
		{
			if (Active && wonPending && !waiting)
			{
				SaveManager.Instance.RefreshDaily();
				int coins = SaveManager.Instance.Data.coins;
				int moves = GameManager.Instance.MoveCount;
				if (!SaveManager.Instance.Transact((GameSaveData save) => (Kind != ChallengeKind.Marathon) ? ChallengeRules.WinSingle(save, Config, run.id, moves, finishTime, GameManager.Instance.UsedPowerup) : ChallengeRules.WinRound(save, Config, run.id, run.round, moves, finishTime, GameManager.Instance.UsedPowerup)))
				{
					ShowResult(success: false, "Result could not be saved.", "Try again after checking storage.");
					return;
				}
				run = SaveManager.Instance.Data.challenges.run;
				int num = SaveManager.Instance.Data.coins - coins;
				ShowResult(success: true, (Kind == ChallengeKind.Marathon && run.round < 4) ? "Round complete!" : "Challenge complete!", $"{moves} moves   {finishTime:0.0}s\n+{num} coins (including earned missions)\n" + ((Kind == ChallengeKind.Marathon) ? $"Round {run.round + 1}/5  |  Lives {run.lives}/3" : "Personal record saved."));
			}
		}

		private void Fail(string reason)
		{
			if (!Active || waiting || wonPending)
			{
				return;
			}
			ready = false;
			if (Kind == ChallengeKind.Marathon)
			{
				SaveManager.Instance.Transact(delegate(GameSaveData save)
				{
					ChallengeRun challengeRun = save.challenges.run;
					if (challengeRun == null || !challengeRun.active || challengeRun.id != run.id)
					{
						return false;
					}
					challengeRun.totalMoves += GameManager.Instance.MoveCount;
					challengeRun.totalTime += GameManager.Instance.ElapsedTime;
					challengeRun.lives--;
					if (challengeRun.lives <= 0)
					{
						challengeRun.active = false;
					}
					return true;
				});
			}
			else
			{
				SaveManager.Instance.Transact(delegate(GameSaveData save)
				{
					if (save.challenges.run == null)
					{
						return false;
					}
					save.challenges.run.active = false;
					return true;
				});
			}
			run = SaveManager.Instance.Data.challenges.run;
			ShowResult(success: false, (Kind == ChallengeKind.Marathon && run.lives <= 0) ? "Marathon ended" : "Challenge failed", reason + "\nNo coins for this failed round." + ((Kind == ChallengeKind.Marathon) ? "\nCompleted-round coins are already saved." : ""));
		}

		private void ShowResult(bool success, string title, string details)
		{
			won = success;
			waiting = true;
			ready = false;
			wonPending = false;
			GameManager.Instance.EndSession();
			gameplay.ShowChallengeReference(show: false);
			UIManager.Instance.HideAllPopups();
			resultTitle.text = title;
			resultDetails.text = details;
			actionLabel.text = ((Kind != ChallengeKind.Marathon || run.lives <= 0 || (success && run.round >= 4)) ? "Play again" : (success ? "Next round" : "Retry round"));
			resultPopup.SetActive(value: true);
			resultPopup.transform.SetAsLastSibling();
		}

		private void Continue()
		{
			if (!Active)
			{
				return;
			}
			if (Kind != ChallengeKind.Marathon || run.lives <= 0 || (won && run.round == 4))
			{
				StartChallenge(Kind, Difficulty);
				return;
			}
			bool advance = won;
			SaveManager.Instance.Transact(delegate(GameSaveData save)
			{
				ChallengeRun challengeRun = save.challenges.run;
				if (challengeRun == null || !challengeRun.active)
				{
					return false;
				}
				if (advance)
				{
					challengeRun.round++;
				}
				challengeRun.roundFinished = false;
				challengeRun.seed = UnityEngine.Random.Range(1, int.MaxValue);
				challengeRun.imageIndex = challengeRun.seed % 30;
				return true;
			});
			StopAllCoroutines();
			StartCoroutine(BeginRound());
		}

		public void Restart()
		{
			if (Active)
			{
				if (Preparing)
				{
					StopAllCoroutines();
					gameplay.ShowChallengeReference(show: false);
				}
				Fail("Round restarted.");
			}
		}

		public void ReturnToHub()
		{
			Exit();
			UIManager.Instance.ShowScreen(UIScreen.MainMenu);
			UIManager.Instance.ShowChallenges();
		}

		public void Exit()
		{
			if (!Active)
			{
				return;
			}
			Active = false;
			ready = false;
			waiting = false;
			wonPending = false;
			StopAllCoroutines();
			gameplay.ShowChallengeReference(show: false);
			resultPopup.SetActive(value: false);
			BoardManager.Instance.SetHiddenTiles(null);
			GameManager.Instance.EndSession();
			ChallengeRun challengeRun = SaveManager.Instance.Data.challenges.run;
			if (challengeRun != null && challengeRun.active)
			{
				SaveManager.Instance.Transact(delegate(GameSaveData save)
				{
					save.challenges.run.active = false;
					return true;
				});
			}
		}
	}
}
