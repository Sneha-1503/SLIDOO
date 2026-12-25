using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Slidoo
{
	public class BoardManager : MonoBehaviour
	{
		private struct MoveRecord
		{
			public int[] board;
		}

		[Header("Board")]
		[SerializeField]
		private RectTransform boardContainer;

		[SerializeField]
		private GameObject tilePrefab;

		[Header("Visuals")]
		[SerializeField]
		private float animDuration = 0.15f;

		[SerializeField]
		private float tileGap = 3f;

		[Header("Puzzle completion")]
		[SerializeField]
		[Min(0.01f)]
		private float finalTileDuration = 0.45f;

		[SerializeField]
		[Min(0f)]
		private float completedImageHold = 0.8f;

		[SerializeField]
		private Vector2 finalTileEntryOffset = new Vector2(0f, -0.8f);

		private int[] _board;

		private int[] _tilePos;

		private Tile[] _tiles;

		private int _emptyPos;

		private Rect[] _uvRects;

		private bool _animating;

		// Moves are serialized by _animating. Keep undo snapshots separate.
		private readonly List<RectTransform> moving = new List<RectTransform>(6);
		private readonly List<Vector2> starts = new List<Vector2>(6);
		private readonly List<Vector2> ends = new List<Vector2>(6);

#if UNITY_ANDROID && !UNITY_EDITOR
		private AndroidJavaObject vibrator;
		private bool vibratorChecked;
		private readonly object[] pulse = { 12L };

		private void VibrateTile()
		{
			try
			{
				if (!vibratorChecked)
				{
					vibratorChecked = true;
					using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
					using var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
					vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator");
				}
				vibrator?.Call("vibrate", pulse);
			}
			catch (AndroidJavaException)
			{
				vibrator?.Dispose();
				vibrator = null;
			}
		}

		private void OnDestroy() => vibrator?.Dispose();
#endif

		private int draggedTile = -1;

		private float lastBoardWidth = -1f;

		private readonly Stack<MoveRecord> moveHistory = new Stack<MoveRecord>();

		[SerializeField]
		private Sprite hintOutline;

		[SerializeField]
		[Min(0.1f)]
		private float hintDuration = 2f;

		private readonly List<GameObject> hintMarkers = new List<GameObject>();

		private Coroutine hintRoutine;

		private Powerup? selectedPowerup;

		private int firstSwapTile = -1;

		public static BoardManager Instance { get; private set; }

		public int GridSize { get; private set; }

		public bool CanInteract
		{
			get
			{
				if (_board != null && !_animating && draggedTile < 0 && GameManager.Instance.IsPlaying)
				{
					return !GameManager.Instance.IsPaused;
				}
				return false;
			}
		}

		public bool SelectingPowerup => selectedPowerup.HasValue;

		public bool CanUndo
		{
			get
			{
				if (CanInteract)
				{
					return moveHistory.Count > 0;
				}
				return false;
			}
		}

		public bool CanHint
		{
			get
			{
				if (CanInteract)
				{
					return hintRoutine == null;
				}
				return false;
			}
		}

		public event Action OnBoardSolved;

		public void CancelPowerup()
		{
			selectedPowerup = null;
			firstSwapTile = -1;
			ClearHint();
		}

		public void SelectPowerup(Powerup type)
		{
			bool num = selectedPowerup == type;
			CancelPowerup();
			if (!num)
			{
				selectedPowerup = type;
			}
		}

		public void SelectPowerupTile(int tile)
		{
			if (!CanInteract || !selectedPowerup.HasValue)
			{
				return;
			}
			Powerup value = selectedPowerup.Value;
			if (value == Powerup.Swap && firstSwapTile < 0)
			{
				firstSwapTile = tile;
				hintRoutine = StartCoroutine(ShowHint(_tilePos[tile], _tilePos[tile]));
				return;
			}
			int num = ((value == Powerup.Swap) ? firstSwapTile : tile);
			int num2 = _tilePos[num];
			int num3 = ((value == Powerup.Swap) ? _tilePos[tile] : tile);
			if (num2 != num3)
			{
				if (!SaveManager.Instance.ConsumePowerup(value))
				{
					CancelPowerup();
					return;
				}
				CancelPowerup();
				StartCoroutine(AnimateMove(num, num2, num3));
			}
		}

		public bool TryUndo()
		{
			CancelPowerup();
			if (!CanUndo || !SaveManager.Instance.ConsumePowerup(Powerup.Undo))
			{
				return false;
			}
			StartCoroutine(AnimateBoard(moveHistory.Pop().board, 1, undo: true));
			return true;
		}

		public bool TryHint()
		{
			if (!CanHint)
			{
				return false;
			}
			CancelPowerup();
			int num = -1;
			int target = -1;
			if (SaveManager.Instance.Data.controlType == 2 && (ChallengeRuntime.Instance == null || !ChallengeRuntime.Instance.Active))
			{
				for (int i = 0; i < _board.Length; i++)
				{
					if (_board[i] >= 0 && _board[i] != i)
					{
						num = i;
						target = _board[i];
						break;
					}
				}
			}
			else
			{
				int num2 = int.MinValue;
				foreach (int neighbor in GetNeighbors(_emptyPos))
				{
					int num3 = _board[neighbor];
					int num4 = Mathf.Abs(neighbor / GridSize - num3 / GridSize) + Mathf.Abs(neighbor % GridSize - num3 % GridSize);
					int num5 = Mathf.Abs(_emptyPos / GridSize - num3 / GridSize) + Mathf.Abs(_emptyPos % GridSize - num3 % GridSize);
					int num6 = num4 - num5;
					if (num6 > num2)
					{
						num2 = num6;
						num = neighbor;
						target = _emptyPos;
					}
				}
			}
			if (num < 0 || !SaveManager.Instance.ConsumePowerup(Powerup.Hint))
			{
				return false;
			}
			hintRoutine = StartCoroutine(ShowHint(num, target));
			return true;
		}

		private IEnumerator ShowHint(int source, int target)
		{
			float num = CalcTileSize(GridSize);
			int[] array = new int[2] { source, target };
			foreach (int pos in array)
			{
				GameObject gameObject = new GameObject("Hint", typeof(RectTransform), typeof(Image));
				RectTransform obj = (RectTransform)gameObject.transform;
				obj.SetParent(boardContainer, worldPositionStays: false);
				Vector2 vector = (obj.pivot = new Vector2(0f, 1f));
				Vector2 anchorMin = (obj.anchorMax = vector);
				obj.anchorMin = anchorMin;
				obj.sizeDelta = new Vector2(num, num);
				obj.anchoredPosition = PosToAnchor(pos, GridSize, num);
				Image component = gameObject.GetComponent<Image>();
				component.sprite = hintOutline;
				component.color = ((hintOutline != null) ? Color.white : new Color(1f, 0.85f, 0.1f, 0.45f));
				component.raycastTarget = false;
				hintMarkers.Add(gameObject);
			}
			yield return new WaitForSecondsRealtime(hintDuration);
			ClearHint();
			hintRoutine = null;
		}

		private void ClearHint()
		{
			foreach (GameObject hintMarker in hintMarkers)
			{
				if (hintMarker != null)
				{
					UnityEngine.Object.Destroy(hintMarker);
				}
			}
			hintMarkers.Clear();
		}

		private void Awake()
		{
			if (Instance != null)
			{
				UnityEngine.Object.Destroy(base.gameObject);
				return;
			}
			Instance = this;
			PuzzleBoardLayout puzzleBoardLayout = boardContainer.parent.GetComponent<PuzzleBoardLayout>();
			if (puzzleBoardLayout == null)
			{
				puzzleBoardLayout = boardContainer.parent.gameObject.AddComponent<PuzzleBoardLayout>();
			}
			puzzleBoardLayout.Refresh();
		}

		private void LateUpdate()
		{
			float width = boardContainer.rect.width;
			if (_tiles != null && !_animating && draggedTile < 0 && !Mathf.Approximately(width, lastBoardWidth))
			{
				lastBoardWidth = width;
				float num = CalcTileSize(GridSize);
				for (int i = 0; i < _tiles.Length; i++)
				{
					RectTransform obj = (RectTransform)_tiles[i].transform;
					obj.sizeDelta = new Vector2(num, num);
					obj.anchoredPosition = PosToAnchor(_tilePos[i], GridSize, num);
				}
			}
		}

		public void BuildBoard(int gridSize, Texture2D texture)
		{
			draggedTile = -1;
			StopAllCoroutines();
			hintRoutine = null;
			ClearHint();
			moveHistory.Clear();
			CancelPowerup();
			_animating = false;
			GridSize = gridSize;
			int num = gridSize * gridSize;
			// Keep the current grid for retries and consecutive levels of the same size.
			if (_tiles == null || _tiles.Length != num)
			{
				foreach (Transform item in boardContainer)
					UnityEngine.Object.Destroy(item.gameObject);
				_tiles = new Tile[num];
				_tilePos = new int[num];
				_uvRects = ImageSlicer.GetUVRects(gridSize);
			}
			_board = new int[num];
			for (int i = 0; i < num; i++)
			{
				_board[i] = i;
			}
			_board[num - 1] = -1;
			_emptyPos = num - 1;
			for (int j = 0; j < num; j++)
			{
				if (_board[j] >= 0)
				{
					_tilePos[_board[j]] = j;
				}
			}
			_tilePos[num - 1] = num - 1;
			float num2 = CalcTileSize(gridSize);
			for (int k = 0; k < num; k++)
			{
				int num3 = _board[k];
				bool num4 = num3 == -1;
				if (num4)
				{
					num3 = num - 1;
				}
				Tile tile = _tiles[num3];
				if (!tile)
				{
					tile = UnityEngine.Object.Instantiate(tilePrefab, boardContainer).GetComponent<Tile>();
					_tiles[num3] = tile;
				}
				GameObject gameObject = tile.gameObject;
				RectTransform component = gameObject.GetComponent<RectTransform>();
				Vector2 vector = (component.pivot = new Vector2(0f, 1f));
				Vector2 anchorMin = (component.anchorMax = vector);
				component.anchorMin = anchorMin;
				component.sizeDelta = new Vector2(num2, num2);
				component.anchoredPosition = PosToAnchor(k, gridSize, num2);
				tile.Initialize(num3, texture, _uvRects[num3]);
				gameObject.SetActive(!num4);
			}
		}

		public void ApplyChallengePuzzle(ChallengePuzzle puzzle)
		{
			if (!puzzle.Validate(GridSize))
			{
				throw new InvalidOperationException("Invalid challenge puzzle.");
			}
			_board = (int[])puzzle.board.Clone();
			_emptyPos = Array.IndexOf(_board, -1);
			float tileSize = CalcTileSize(GridSize);
			for (int i = 0; i < _board.Length; i++)
			{
				int num = _board[i];
				if (num >= 0)
				{
					_tilePos[num] = i;
					((RectTransform)_tiles[num].transform).anchoredPosition = PosToAnchor(i, GridSize, tileSize);
				}
			}
		}

		public void SetHiddenTiles(bool[] hidden)
		{
			if (_tiles != null)
			{
				for (int i = 0; i < _tiles.Length - 1; i++)
				{
					RawImage component = _tiles[i].GetComponent<RawImage>();
					component.texture = ((hidden != null && hidden[i]) ? null : _tiles[i].GetTexture());
					component.color = ((hidden != null && hidden[i]) ? new Color(0.32f, 0.19f, 0.07f, 1f) : Color.white);
				}
			}
		}

		public void ShuffleBoard(int depth)
		{
			int num = -1;
			float tileSize = CalcTileSize(GridSize);
			for (int i = 0; i < depth; i++)
			{
				List<int> neighbors = GetNeighbors(_emptyPos);
				if (num >= 0)
				{
					neighbors.Remove(num);
				}
				int num2 = neighbors[UnityEngine.Random.Range(0, neighbors.Count)];
				num = _emptyPos;
				SwapInstant(num2, _emptyPos);
			}
			for (int j = 0; j < _board.Length; j++)
			{
				int num3 = _board[j];
				if (num3 >= 0)
				{
					_tiles[num3].GetComponent<RectTransform>().anchoredPosition = PosToAnchor(j, GridSize, tileSize);
				}
			}
		}

		public void TryMoveTile(int tileIndex, Vector2 swipeDir)
		{
			if (!_animating && draggedTile < 0 && Time.timeScale != 0f && GameManager.Instance.IsPlaying && !GameManager.Instance.IsPaused && _tiles != null && tileIndex >= 0 && tileIndex < _tiles.Length - 1)
			{
				int num = _tilePos[tileIndex];
				int neighborInDir = GetNeighborInDir(num, swipeDir);
				int movedTiles = 0;
				int[] array = ((neighborInDir < 0) ? null : TileLineSlide.TryCreateDirectional(_board, GridSize, num, neighborInDir / GridSize - num / GridSize, neighborInDir % GridSize - num % GridSize, out movedTiles));
				if (array == null)
				{
					AudioManager.Instance.PlayError();
				}
				else
				{
					StartCoroutine(AnimateBoard(array, movedTiles));
				}
			}
		}

		public void TryTapTile(int tileIndex)
		{
			if (!_animating && draggedTile < 0 && Time.timeScale != 0f && GameManager.Instance.IsPlaying && !GameManager.Instance.IsPaused && _tiles != null && tileIndex >= 0 && tileIndex < _tiles.Length - 1)
			{
				int tappedPosition = _tilePos[tileIndex];
				int movedTiles;
				int[] array = TileLineSlide.TryCreate(_board, GridSize, tappedPosition, out movedTiles);
				if (array == null)
				{
					AudioManager.Instance.PlayError();
				}
				else
				{
					StartCoroutine(AnimateBoard(array, movedTiles));
				}
			}
		}

		public bool BeginTileDrag(int tileIndex, out Vector2 origin)
		{
			origin = Vector2.zero;
			if (_animating || draggedTile >= 0 || Time.timeScale == 0f || !GameManager.Instance.IsPlaying || GameManager.Instance.IsPaused)
			{
				return false;
			}
			origin = PosToAnchor(_tilePos[tileIndex], GridSize, CalcTileSize(GridSize));
			draggedTile = tileIndex;
			_tiles[tileIndex].transform.SetAsLastSibling();
			return true;
		}

		public void EndTileDrag(int tileIndex, Vector2 localDropPoint, bool cancel = false)
		{
			if (draggedTile == tileIndex)
			{
				draggedTile = -1;
				int num = _tilePos[tileIndex];
				Rect rect = boardContainer.rect;
				int num2 = -1;
				if (!cancel && rect.Contains(localDropPoint))
				{
					float num3 = CalcTileSize(GridSize) + tileGap;
					int num4 = Mathf.Clamp(Mathf.FloorToInt((localDropPoint.x - rect.xMin) / num3), 0, GridSize - 1);
					num2 = Mathf.Clamp(Mathf.FloorToInt((rect.yMax - localDropPoint.y) / num3), 0, GridSize - 1) * GridSize + num4;
				}
				if (num2 >= 0 && num2 != num && GameManager.Instance.IsPlaying && !GameManager.Instance.IsPaused && Time.timeScale > 0f)
				{
					StartCoroutine(AnimateMove(tileIndex, num, num2));
				}
				else
				{
					_tiles[tileIndex].GetComponent<RectTransform>().anchoredPosition = PosToAnchor(num, GridSize, CalcTileSize(GridSize));
				}
			}
		}

		private float CalcTileSize(int gridSize)
		{
			return (boardContainer.rect.width - tileGap * (float)(gridSize - 1)) / (float)gridSize;
		}

		private Vector2 PosToAnchor(int pos, int gridSize, float tileSize)
		{
			int num = pos / gridSize;
			float x = (float)(pos % gridSize) * (tileSize + tileGap);
			float y = 0f - (float)num * (tileSize + tileGap);
			return new Vector2(x, y);
		}

		private void SwapInstant(int from, int to)
		{
			int num = _board[from];
			_board[to] = num;
			_board[from] = -1;
			if (num >= 0)
			{
				_tilePos[num] = to;
			}
			_emptyPos = from;
		}

		private IEnumerator AnimateMove(int tileIndex, int fromPos, int toPos, bool undo = false)
		{
			int[] array = (int[])_board.Clone();
			array[fromPos] = array[toPos];
			array[toPos] = tileIndex;
			return AnimateBoard(array, 1, undo);
		}

		private IEnumerator AnimateBoard(int[] next, int moveCount, bool undo = false)
		{
			_animating = true;
			if (hintRoutine != null)
			{
				StopCoroutine(hintRoutine);
			}
			hintRoutine = null;
			ClearHint();
			if (!undo)
			{
				moveHistory.Push(new MoveRecord
				{
					board = (int[])_board.Clone()
				});
			}
			for (int i = 0; i < moveCount; i++)
			{
				GameManager.Instance.RegisterMove();
			}
			AudioManager.Instance.PlayTileSlide();
#if UNITY_ANDROID && !UNITY_EDITOR
			if (SaveManager.Instance.Data.vibrationEnabled) VibrateTile();
#endif
			float tileSize = CalcTileSize(GridSize);
			moving.Clear();
			starts.Clear();
			ends.Clear();
			for (int j = 0; j < next.Length; j++)
			{
				int num = next[j];
				if (num < 0)
				{
					_emptyPos = j;
					continue;
				}
				if (_tilePos[num] != j)
				{
					RectTransform rectTransform = (RectTransform)_tiles[num].transform;
					moving.Add(rectTransform);
					starts.Add(rectTransform.anchoredPosition);
					ends.Add(PosToAnchor(j, GridSize, tileSize));
				}
				_tilePos[num] = j;
			}
			_board = next;
			if (ChallengeRuntime.Instance != null)
			{
				ChallengeRuntime.Instance.OnBoardMove(CheckWin());
			}
			float elapsed = 0f;
			while (elapsed < animDuration)
			{
				elapsed += Time.deltaTime;
				float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / animDuration));
				for (int k = 0; k < moving.Count; k++)
				{
					moving[k].anchoredPosition = Vector2.Lerp(starts[k], ends[k], t);
				}
				yield return null;
			}
			for (int l = 0; l < moving.Count; l++)
			{
				moving[l].anchoredPosition = ends[l];
			}
			if (CheckWin() && GameManager.Instance.IsPlaying)
			{
				yield return CompleteImage();
			}
			_animating = false;
		}

		private IEnumerator CompleteImage()
		{
			SetHiddenTiles(null);
			GameManager.Instance.PauseGame();
			Tile tile = _tiles[_tiles.Length - 1];
			RectTransform rect = (RectTransform)tile.transform;
			RawImage image = tile.GetComponent<RawImage>();
			Color color = image.color;
			image.raycastTarget = false;
			tile.gameObject.SetActive(value: true);
			float elapsed = 0f;
			while (elapsed < finalTileDuration)
			{
				float num = CalcTileSize(GridSize);
				Vector2 vector = PosToAnchor(_board.Length - 1, GridSize, num);
				float num2 = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / finalTileDuration));
				rect.sizeDelta = new Vector2(num, num);
				rect.anchoredPosition = vector + finalTileEntryOffset * num * (1f - num2);
				image.color = new Color(color.r, color.g, color.b, color.a * num2);
				elapsed += Time.unscaledDeltaTime;
				yield return null;
			}
			image.color = color;
			rect.anchoredPosition = PosToAnchor(_board.Length - 1, GridSize, CalcTileSize(GridSize));
			yield return new WaitForSecondsRealtime(completedImageHold);
			this.OnBoardSolved?.Invoke();
			GameManager.Instance.OnPuzzleSolved();
		}

		private bool CheckWin()
		{
			int num = _board.Length - 1;
			if (_board[num] != -1)
			{
				return false;
			}
			for (int i = 0; i < num; i++)
			{
				if (_board[i] != i)
				{
					return false;
				}
			}
			return true;
		}

		private List<int> GetNeighbors(int pos)
		{
			List<int> list = new List<int>(4);
			int num = pos / GridSize;
			int num2 = pos % GridSize;
			if (num > 0)
			{
				list.Add(pos - GridSize);
			}
			if (num < GridSize - 1)
			{
				list.Add(pos + GridSize);
			}
			if (num2 > 0)
			{
				list.Add(pos - 1);
			}
			if (num2 < GridSize - 1)
			{
				list.Add(pos + 1);
			}
			return list;
		}

		private int GetNeighborInDir(int pos, Vector2 dir)
		{
			int num = pos / GridSize;
			int num2 = pos % GridSize;
			int num3 = num;
			int num4 = num2;
			if (dir.y > 0.5f)
			{
				num3--;
			}
			else if (dir.y < -0.5f)
			{
				num3++;
			}
			else if (dir.x < -0.5f)
			{
				num4--;
			}
			else
			{
				if (!(dir.x > 0.5f))
				{
					return -1;
				}
				num4++;
			}
			if (num3 < 0 || num3 >= GridSize || num4 < 0 || num4 >= GridSize)
			{
				return -1;
			}
			return num3 * GridSize + num4;
		}

		public Texture2D GetCurrentTexture()
		{
			if (_tiles != null && _tiles.Length != 0 && _tiles[0] != null)
			{
				return _tiles[0].GetTexture();
			}
			return null;
		}
	}
}
