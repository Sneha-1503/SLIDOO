using System;
using UnityEngine;

namespace Slidoo
{
	public class GameManager : MonoBehaviour
	{
		private int normalSwapBudget;

		public static GameManager Instance { get; private set; }

		public GameMode CurrentMode { get; private set; }

		public int CurrentLevelIndex { get; private set; }

		public int CurrentShuffleDepth { get; private set; }

		public bool UsedPowerup { get; private set; }

		public int LastCoinReward { get; private set; }

		public int MoveCount { get; private set; }

		public float ElapsedTime { get; private set; }

		public bool IsPlaying { get; private set; }

		public bool IsPaused { get; private set; }

		public event Action<int> OnMoveCountChanged;

		public event Action<float> OnTimeChanged;

		public event Action<int, int, float, bool> OnLevelWon;

		public void SetNormalPuzzleBudgets(int slideMoves, int swapMoves)
		{
			CurrentShuffleDepth = slideMoves;
			normalSwapBudget = Mathf.Max(1, swapMoves);
		}

		public void MarkPowerupUsed()
		{
			UsedPowerup = true;
		}

		public void EndSession()
		{
			IsPlaying = false;
			IsPaused = true;
		}

		private void Awake()
		{
			if (Instance != null)
			{
				UnityEngine.Object.Destroy(base.gameObject);
			}
			else
			{
				Instance = this;
			}
		}

		private void Update()
		{
			if (IsPlaying && !IsPaused)
			{
				ElapsedTime += Time.deltaTime;
				this.OnTimeChanged?.Invoke(ElapsedTime);
			}
		}

		public void StartLevel(GameMode mode, int levelIndex)
		{
			CurrentMode = mode;
			CurrentLevelIndex = levelIndex;
			CurrentShuffleDepth = ModeConfig.GetShuffleDepth(mode, levelIndex);
			normalSwapBudget = 0;
			UsedPowerup = false;
			MoveCount = 0;
			ElapsedTime = 0f;
			IsPlaying = true;
			IsPaused = false;
		}

		public void RegisterMove()
		{
			if (IsPlaying && !IsPaused)
			{
				if (MoveCount == 0)
				{
					SaveManager.Instance.RecordDailyPlay();
				}
				MoveCount++;
				this.OnMoveCountChanged?.Invoke(MoveCount);
			}
		}

		public void PauseGame()
		{
			if (IsPlaying)
			{
				IsPaused = true;
			}
		}

		public void ResumeGame()
		{
			IsPaused = false;
		}

		public void RestartLevel()
		{
			UsedPowerup = false;
			MoveCount = 0;
			ElapsedTime = 0f;
			IsPlaying = true;
			IsPaused = false;
		}

		public void OnPuzzleSolved()
		{
			if (!IsPlaying)
			{
				return;
			}
			if (ChallengeRuntime.Instance != null && ChallengeRuntime.Instance.Active)
			{
				ChallengeRuntime.Instance.Complete();
				return;
			}
			IsPlaying = false;
			SaveManager.Instance.RefreshDaily();
			int shuffleDepth = ((SaveManager.Instance.Data.controlType == 2 && normalSwapBudget > 0) ? normalSwapBudget : CurrentShuffleDepth);
			int stars = ModeConfig.GetStars(MoveCount, shuffleDepth);
			GameSaveData data = SaveManager.Instance.Data;
			ModeSave modeSave = data.modes[(int)CurrentMode];
			LevelSave levelSave = modeSave.levels[CurrentLevelIndex];
			if (stars > levelSave.stars)
			{
				levelSave.stars = stars;
			}
			if (levelSave.bestMoves == 0 || MoveCount < levelSave.bestMoves)
			{
				levelSave.bestMoves = MoveCount;
			}
			if (levelSave.bestTime == 0f || ElapsedTime < levelSave.bestTime)
			{
				levelSave.bestTime = ElapsedTime;
			}
			int num = CurrentLevelIndex + 1;
			if (num < 30)
			{
				modeSave.levels[num].unlocked = true;
			}
			bool arg = false;
			int num2 = (int)(CurrentMode + 1);
			if (num2 < 4 && modeSave.CompletedCount() >= 15 && !data.modes[num2].modeUnlocked)
			{
				data.modes[num2].modeUnlocked = true;
				data.modes[num2].levels[0].unlocked = true;
				arg = true;
			}
			LastCoinReward = EconomyRules.AwardLevel(data, SaveManager.Instance.EconomyConfig, (int)CurrentMode, CurrentLevelIndex, stars);
			ChallengeRules.RecordPuzzle(data, SaveManager.Instance.ChallengeConfig, (int)CurrentMode, CurrentLevelIndex, stars, UsedPowerup);
			SaveManager.Instance.SaveData();
			this.OnLevelWon?.Invoke(stars, MoveCount, ElapsedTime, arg);
		}

		[ContextMenu("DEBUG – Unlock Everything")]
		public void DEBUG_UnlockAll()
		{
			ModeSave[] modes = SaveManager.Instance.Data.modes;
			foreach (ModeSave obj in modes)
			{
				obj.modeUnlocked = true;
				LevelSave[] levels = obj.levels;
				for (int j = 0; j < levels.Length; j++)
				{
					levels[j].unlocked = true;
				}
			}
			SaveManager.Instance.SaveData();
			Debug.Log("[DEBUG] All modes and levels unlocked.");
		}
	}
}
