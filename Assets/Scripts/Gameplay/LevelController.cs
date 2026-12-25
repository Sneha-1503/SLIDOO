using System.Collections;
using UnityEngine;

namespace Slidoo
{
	public class LevelController : MonoBehaviour
	{
		[SerializeField]
		private GameplayUI gameplayUI;

		[Header("Normal level progression (Easy, Medium, Hard, Master)")]
		[SerializeField]
		private NormalPuzzleDifficulty normalDifficulty = new NormalPuzzleDifficulty();

		private ChallengePuzzle currentPuzzle;

		private Texture2D _currentTexture;

		public static LevelController Instance { get; private set; }

		private void Awake()
		{
			if (Instance != null)
			{
				Object.Destroy(base.gameObject);
			}
			else
			{
				Instance = this;
			}
		}

		private void OnEnable()
		{
			if (BoardManager.Instance != null)
			{
				BoardManager.Instance.OnBoardSolved += HandleBoardSolved;
			}
		}

		private void OnDisable()
		{
			if (BoardManager.Instance != null)
			{
				BoardManager.Instance.OnBoardSolved -= HandleBoardSolved;
			}
		}

		public void LoadLevel(GameMode mode, int levelIndex)
		{
			if (ChallengeRuntime.Instance != null)
			{
				ChallengeRuntime.Instance.Exit();
			}
			Texture2D texture2D = Resources.Load<Texture2D>(CollectionProgress.ImagePath(levelIndex));
			if (texture2D == null)
			{
				Debug.LogError($"Missing fixed image for level {levelIndex + 1}.");
				return;
			}
			StopAllCoroutines();
			_currentTexture = texture2D;
			currentPuzzle = normalDifficulty.Generate(mode, levelIndex, Random.Range(0, int.MaxValue));
			GameManager.Instance.StartLevel(mode, levelIndex);
			UIManager.Instance.ShowScreen(UIScreen.Gameplay);
			gameplayUI.ResetUI();
			StartCoroutine(BuildAfterLayout(mode, levelIndex));
		}

		public void RestartCurrentLevel()
		{
			if (ChallengeRuntime.Instance != null && ChallengeRuntime.Instance.Active)
			{
				ChallengeRuntime.Instance.Restart();
				return;
			}
			GameManager.Instance.RestartLevel();
			int gridSize = ModeConfig.GetGridSize(GameManager.Instance.CurrentMode);
			StopAllCoroutines();
			BoardManager.Instance.BuildBoard(gridSize, _currentTexture);
			StartCoroutine(ShuffleAfterFrame());
			gameplayUI.ResetUI();
		}

		private IEnumerator BuildAfterLayout(GameMode mode, int levelIndex)
		{
			yield return null;
			int gridSize = ModeConfig.GetGridSize(mode);
			BoardManager.Instance.BuildBoard(gridSize, _currentTexture);
			yield return null;
			ApplyNormalPuzzle();
			gameplayUI.SetPreviewTexture(_currentTexture);
			gameplayUI.ResetUI();
			if (mode == GameMode.Easy && levelIndex == 0)
				UIManager.Instance.ShowFirstLevelTutorial();
		}

		private IEnumerator ShuffleAfterFrame()
		{
			yield return null;
			ApplyNormalPuzzle();
		}

		private void ApplyNormalPuzzle()
		{
			BoardManager.Instance.ApplyChallengePuzzle(currentPuzzle);
			GameManager.Instance.SetNormalPuzzleBudgets(currentPuzzle.minimumMoves, NormalPuzzleDifficulty.MinimumSwaps(currentPuzzle.board));
		}

		private void HandleBoardSolved()
		{
		}
	}
}
