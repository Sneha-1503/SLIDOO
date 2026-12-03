using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Slidoo
{
    /// <summary>
    /// Owns the grid. Responsible for:
    ///   • Building tile GameObjects from a texture
    ///   • Shuffling (always-solvable, never undoes last move)
    ///   • Responding to swipe inputs routed from Tile components
    ///   • Win detection
    /// </summary>
    public class BoardManager : MonoBehaviour
    {
        public static BoardManager Instance { get; private set; }

        // ── Inspector references ─────────────────────────────────────────────────
        [Header("Board")]
        [SerializeField] private RectTransform boardContainer;   // square panel that holds tiles
        [SerializeField] private GameObject    tilePrefab;       // has Tile + RawImage

        [Header("Visuals")]
        [SerializeField] private float animDuration = 0.15f;
        [SerializeField] private float tileGap      = 3f;
        [Header("Puzzle completion")]
        [SerializeField, Min(.01f)] private float finalTileDuration = .45f;
        [SerializeField, Min(0)] private float completedImageHold = .8f;
        [SerializeField] private Vector2 finalTileEntryOffset = new Vector2(0, -.8f);

        // ── Board state ──────────────────────────────────────────────────────────
        public int GridSize { get; private set; }

        private int[]  _board;          // _board[position] = tileIndex  (-1 = empty)
        private int[]  _tilePos;        // _tilePos[tileIndex] = position
        private Tile[] _tiles;          // indexed by tileIndex (0 … n²-2)
        private int    _emptyPos;       // flat position of the empty slot
        private Rect[] _uvRects;
        private bool   _animating;
        private int draggedTile = -1;
        private float lastBoardWidth = -1;
        private struct MoveRecord
        {
            public int tile;
            public int from;
            public int to;
        }
        private readonly Stack<MoveRecord> moveHistory = new Stack<MoveRecord>();
        [SerializeField] private Sprite hintOutline;
        [SerializeField, Min(.1f)] private float hintDuration = 2f;
        private readonly List<GameObject> hintMarkers = new List<GameObject>();
        private Coroutine hintRoutine;

        public bool CanInteract => _board != null && !_animating && draggedTile < 0
            && GameManager.Instance.IsPlaying && !GameManager.Instance.IsPaused;
        private Powerup? selectedPowerup;
        private int firstSwapTile = -1;
        public bool SelectingPowerup => selectedPowerup.HasValue;
        public void CancelPowerup() { selectedPowerup = null; firstSwapTile = -1; ClearHint(); }
        public void SelectPowerup(Powerup type)
        {
            bool cancel = selectedPowerup == type;
            CancelPowerup();
            if (!cancel) selectedPowerup = type;
        }
        public void SelectPowerupTile(int tile)
        {
            if (!CanInteract || !selectedPowerup.HasValue) return;
            var type = selectedPowerup.Value;
            if (type == Powerup.Swap && firstSwapTile < 0)
            {
                firstSwapTile = tile;
                hintRoutine = StartCoroutine(ShowHint(_tilePos[tile], _tilePos[tile]));
                return;
            }
            int moving = type == Powerup.Swap ? firstSwapTile : tile;
            int from = _tilePos[moving];
            int target = type == Powerup.Swap ? _tilePos[tile] : tile;
            if (from == target) return;
            if (!SaveManager.Instance.ConsumePowerup(type)) { CancelPowerup(); return; }
            CancelPowerup();
            StartCoroutine(AnimateMove(moving, from, target));
        }
        public bool CanUndo => CanInteract && moveHistory.Count > 0;
        public bool CanHint => CanInteract && hintRoutine == null;

        public bool TryUndo()
        {
            CancelPowerup();
            if (!CanUndo || !SaveManager.Instance.ConsumePowerup(Powerup.Undo)) return false;
            var last = moveHistory.Pop();
            StartCoroutine(AnimateMove(last.tile, last.to, last.from, true));
            return true;
        }

        public bool TryHint()
        {
            if (!CanHint) return false;
            CancelPowerup();
            int source = -1;
            int target = -1;
            if ((ControlType)SaveManager.Instance.Data.controlType == ControlType.Drag
                && (ChallengeRuntime.Instance == null || !ChallengeRuntime.Instance.Active))
            {
                for (int i = 0; i < _board.Length; i++)
                    if (_board[i] >= 0 && _board[i] != i)
                    { source = i; target = _board[i]; break; }
            }
            else
            {
                int bestGain = int.MinValue;
                foreach (int position in GetNeighbors(_emptyPos))
                {
                    int tile = _board[position];
                    int oldDistance = Mathf.Abs(position / GridSize - tile / GridSize)
                        + Mathf.Abs(position % GridSize - tile % GridSize);
                    int newDistance = Mathf.Abs(_emptyPos / GridSize - tile / GridSize)
                        + Mathf.Abs(_emptyPos % GridSize - tile % GridSize);
                    int gain = oldDistance - newDistance;
                    if (gain > bestGain) { bestGain = gain; source = position; target = _emptyPos; }
                }
            }
            if (source < 0 || !SaveManager.Instance.ConsumePowerup(Powerup.Hint)) return false;
            hintRoutine = StartCoroutine(ShowHint(source, target));
            return true;
        }

        private IEnumerator ShowHint(int source, int target)
        {
            float size = CalcTileSize(GridSize);
            foreach (int position in new[] { source, target })
            {
                var marker = new GameObject("Hint", typeof(RectTransform), typeof(Image));
                var rect = (RectTransform)marker.transform;
                rect.SetParent(boardContainer, false);
                rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
                rect.sizeDelta = new Vector2(size, size);
                rect.anchoredPosition = PosToAnchor(position, GridSize, size);
                var image = marker.GetComponent<Image>();
                image.sprite = hintOutline;
                image.color = hintOutline != null ? Color.white : new Color(1, .85f, .1f, .45f);
                image.raycastTarget = false;
                hintMarkers.Add(marker);
            }
            yield return new WaitForSecondsRealtime(hintDuration);
            ClearHint();
            hintRoutine = null;
        }

        private void ClearHint()
        {
            foreach (var marker in hintMarkers) if (marker != null) Destroy(marker);
            hintMarkers.Clear();
        }


        // ── Events ───────────────────────────────────────────────────────────────
        public event System.Action OnBoardSolved;

        // ─────────────────────────────────────────────────────────────────────────
        private void Awake()
        {
            if (Instance != null) { Destroy(gameObject); return; }
            Instance = this;
            var layout = boardContainer.parent.GetComponent<PuzzleBoardLayout>();
            if (layout == null) layout = boardContainer.parent.gameObject.AddComponent<PuzzleBoardLayout>();
            layout.Refresh();
        }

        private void LateUpdate()
        {
            var layout = boardContainer.parent.GetComponent<PuzzleBoardLayout>();
            layout.Refresh();
            float width = boardContainer.rect.width;
            if (_tiles == null || _animating || draggedTile >= 0 || Mathf.Approximately(width, lastBoardWidth)) return;
            lastBoardWidth = width;
            float size = CalcTileSize(GridSize);
            for (int i = 0; i < _tiles.Length; i++)
            {
                var rect = (RectTransform)_tiles[i].transform;
                rect.sizeDelta = new Vector2(size, size);
                rect.anchoredPosition = PosToAnchor(_tilePos[i], GridSize, size);
            }
        }

        // ── Public API ───────────────────────────────────────────────────────────

        /// <summary>Call this after the board container has its final size.</summary>
        public void BuildBoard(int gridSize, Texture2D texture)
        {
            draggedTile = -1;
            StopAllCoroutines();
            hintRoutine = null;
            ClearHint();
            moveHistory.Clear();
            CancelPowerup();
            // Clear previous tiles
            foreach (Transform t in boardContainer) Destroy(t.gameObject);
            _animating = false;

            GridSize = gridSize;
            int total = gridSize * gridSize;

            _board   = new int[total];
            _tilePos = new int[total];
            _tiles   = new Tile[total];   // last slot is empty
            _uvRects = ImageSlicer.GetUVRects(gridSize);

            // Solved state: board[i] = i, empty = last cell
            for (int i = 0; i < total; i++) _board[i] = i;
            _board[total - 1] = -1;
            _emptyPos          = total - 1;
            for (int i = 0; i < total; i++)
                if (_board[i] >= 0) _tilePos[_board[i]] = i;

            _tilePos[total - 1] = total - 1;
            float tileSize = CalcTileSize(gridSize);

            // Instantiate tiles
            for (int pos = 0; pos < total; pos++)
            {
                int ti = _board[pos];
                bool finalTile = ti == -1;
                if (finalTile) ti = total - 1;

                GameObject go = Instantiate(tilePrefab, boardContainer);
                RectTransform rt = go.GetComponent<RectTransform>();
                rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0, 1); // top-left anchor
                rt.sizeDelta       = new Vector2(tileSize, tileSize);
                rt.anchoredPosition = PosToAnchor(pos, gridSize, tileSize);

                Tile tile = go.GetComponent<Tile>();
                tile.Initialize(ti, texture, _uvRects[ti]);
                _tiles[ti] = tile;
                if (finalTile) go.SetActive(false);
            }
        }

        public void ApplyChallengePuzzle(ChallengePuzzle puzzle)
        {
            if (!puzzle.Validate(GridSize)) throw new System.InvalidOperationException("Invalid challenge puzzle.");
            _board = (int[])puzzle.board.Clone();
            _emptyPos = System.Array.IndexOf(_board, -1);
            float size = CalcTileSize(GridSize);
            for (int pos = 0; pos < _board.Length; pos++)
            {
                int tile = _board[pos]; if (tile < 0) continue;
                _tilePos[tile] = pos;
                ((RectTransform)_tiles[tile].transform).anchoredPosition = PosToAnchor(pos, GridSize, size);
            }
        }
        public void SetHiddenTiles(bool[] hidden)
        {
            if (_tiles == null) return;
            for (int i = 0; i < _tiles.Length - 1; i++)
            {
                var image = _tiles[i].GetComponent<RawImage>();
                image.texture = hidden != null && hidden[i] ? null : _tiles[i].GetTexture();
                image.color = hidden != null && hidden[i] ? new Color(.32f,.19f,.07f,1) : Color.white;
            }
        }

        /// <summary>Shuffles from solved state using N valid random moves.</summary>
        public void ShuffleBoard(int depth)
        {
            int lastEmptyPos = -1;
            float tileSize   = CalcTileSize(GridSize);

            for (int i = 0; i < depth; i++)
            {
                var neighbors = GetNeighbors(_emptyPos);
                if (lastEmptyPos >= 0) neighbors.Remove(lastEmptyPos);
                int picked = neighbors[Random.Range(0, neighbors.Count)];
                lastEmptyPos = _emptyPos;
                SwapInstant(picked, _emptyPos);
            }

            // Snap all tiles to their new positions
            for (int pos = 0; pos < _board.Length; pos++)
            {
                int ti = _board[pos];
                if (ti < 0) continue;
                _tiles[ti].GetComponent<RectTransform>().anchoredPosition =
                    PosToAnchor(pos, GridSize, tileSize);
            }
        }

        /// <summary>Called by a Tile when the player swipes on it.</summary>
        public void TryMoveTile(int tileIndex, Vector2 swipeDir)
        {
            if (_animating || draggedTile >= 0 || Time.timeScale == 0 || !GameManager.Instance.IsPlaying || GameManager.Instance.IsPaused) return;

            int tilePos   = _tilePos[tileIndex];
            int targetPos = GetNeighborInDir(tilePos, swipeDir);

            if (targetPos != _emptyPos)
            {
                AudioManager.Instance.PlayError();
                return;
            }

            StartCoroutine(AnimateMove(tileIndex, tilePos, targetPos));
        }

        public void TryTapTile(int tileIndex)
        {
            if (_animating || draggedTile >= 0 || Time.timeScale == 0 || !GameManager.Instance.IsPlaying || GameManager.Instance.IsPaused) return;
            int position = _tilePos[tileIndex];
            if (!GetNeighbors(_emptyPos).Contains(position))
            {
                AudioManager.Instance.PlayError();
                return;
            }
            StartCoroutine(AnimateMove(tileIndex, position, _emptyPos));
        }

        public bool BeginTileDrag(int tileIndex, out Vector2 origin)
        {
            origin = Vector2.zero;
            if (_animating || draggedTile >= 0 || Time.timeScale == 0 ||
                !GameManager.Instance.IsPlaying || GameManager.Instance.IsPaused) return false;
            origin = PosToAnchor(_tilePos[tileIndex], GridSize, CalcTileSize(GridSize));
            draggedTile = tileIndex;
            _tiles[tileIndex].transform.SetAsLastSibling();
            return true;
        }

        public void EndTileDrag(int tileIndex, Vector2 localDropPoint, bool cancel = false)
        {
            if (draggedTile != tileIndex) return;
            draggedTile = -1;
            int from = _tilePos[tileIndex];
            Rect bounds = boardContainer.rect;
            int target = -1;
            if (!cancel && bounds.Contains(localDropPoint))
            {
                float stride = CalcTileSize(GridSize) + tileGap;
                int column = Mathf.Clamp(Mathf.FloorToInt((localDropPoint.x - bounds.xMin) / stride), 0, GridSize - 1);
                int row = Mathf.Clamp(Mathf.FloorToInt((bounds.yMax - localDropPoint.y) / stride), 0, GridSize - 1);
                target = row * GridSize + column;
            }
            if (target >= 0 && target != from && GameManager.Instance.IsPlaying &&
                !GameManager.Instance.IsPaused && Time.timeScale > 0)
                StartCoroutine(AnimateMove(tileIndex, from, target));
            else
                _tiles[tileIndex].GetComponent<RectTransform>().anchoredPosition =
                    PosToAnchor(from, GridSize, CalcTileSize(GridSize));
        }

        // ── Helpers ──────────────────────────────────────────────────────────────

        private float CalcTileSize(int gridSize)
        {
            float board = boardContainer.rect.width;
            return (board - tileGap * (gridSize - 1)) / gridSize;
        }

        private Vector2 PosToAnchor(int pos, int gridSize, float tileSize)
        {
            int row = pos / gridSize;
            int col = pos % gridSize;
            float x = col * (tileSize + tileGap);
            float y = -(row * (tileSize + tileGap));
            return new Vector2(x, y);
        }

        private void SwapInstant(int from, int to)
        {
            int ti      = _board[from];
            _board[to]  = ti;
            _board[from] = -1;
            if (ti >= 0) _tilePos[ti] = to;
            _emptyPos   = from;
        }

        private IEnumerator AnimateMove(int tileIndex, int fromPos, int toPos, bool undo = false)
        {
            _animating = true;
            if (hintRoutine != null) StopCoroutine(hintRoutine);
            hintRoutine = null;
            ClearHint();
            if (!undo) moveHistory.Push(new MoveRecord { tile = tileIndex, from = fromPos, to = toPos });
            // Undo keeps the move counter as total actions for star scoring.
            GameManager.Instance.RegisterMove();
            AudioManager.Instance.PlayTileSlide();
#if UNITY_ANDROID && !UNITY_EDITOR
            if (SaveManager.Instance.Data.vibrationEnabled)
            {
                try
                {
                    using (var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                    using (var activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity"))
                    using (var vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator"))
                    {
                        if (vibrator != null) vibrator.Call("vibrate", 12L);
                    }
                }
                catch { }
            }
#endif

            float    tileSize = CalcTileSize(GridSize);
            Vector2  startA   = _tiles[tileIndex].GetComponent<RectTransform>().anchoredPosition;
            Vector2  endA     = PosToAnchor(toPos,   GridSize, tileSize);
            RectTransform rt  = _tiles[tileIndex].GetComponent<RectTransform>();

            int other = _board[toPos];
            RectTransform otherRect = other >= 0 ? (RectTransform)_tiles[other].transform : null;
            Vector2 otherStart = otherRect != null ? otherRect.anchoredPosition : Vector2.zero;
            Vector2 otherEnd = PosToAnchor(fromPos, GridSize, tileSize);

            // Update both sides of the swap together.
            _board[toPos]   = tileIndex;
            _board[fromPos] = other;
            _tilePos[tileIndex] = toPos;
            if (other >= 0) _tilePos[other] = fromPos;
            else _emptyPos = fromPos;

            if (ChallengeRuntime.Instance != null) ChallengeRuntime.Instance.OnBoardMove(CheckWin());
            float elapsed = 0f;
            while (elapsed < animDuration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / animDuration));
                rt.anchoredPosition = Vector2.Lerp(startA, endA, t);
                if (otherRect != null) otherRect.anchoredPosition = Vector2.Lerp(otherStart, otherEnd, t);
                yield return null;
            }
            rt.anchoredPosition = endA;
            if (otherRect != null) otherRect.anchoredPosition = otherEnd;

            if (CheckWin() && GameManager.Instance.IsPlaying)
                yield return CompleteImage();
            _animating = false;
        }

        private IEnumerator CompleteImage()
        {
            SetHiddenTiles(null);
            // Freeze the result while the final piece settles into place.
            GameManager.Instance.PauseGame();
            var finalTile = _tiles[_tiles.Length - 1];
            var rect = (RectTransform)finalTile.transform;
            var image = finalTile.GetComponent<RawImage>();
            Color color = image.color;
            image.raycastTarget = false;
            finalTile.gameObject.SetActive(true);
            float elapsed = 0;
            while (elapsed < finalTileDuration)
            {
                float size = CalcTileSize(GridSize);
                Vector2 target = PosToAnchor(_board.Length - 1, GridSize, size);
                float t = Mathf.SmoothStep(0, 1, Mathf.Clamp01(elapsed / finalTileDuration));
                rect.sizeDelta = new Vector2(size, size);
                rect.anchoredPosition = target + finalTileEntryOffset * size * (1 - t);
                image.color = new Color(color.r, color.g, color.b, color.a * t);
                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }
            image.color = color;
            rect.anchoredPosition = PosToAnchor(_board.Length - 1, GridSize, CalcTileSize(GridSize));
            yield return new WaitForSecondsRealtime(completedImageHold);
            OnBoardSolved?.Invoke();
            GameManager.Instance.OnPuzzleSolved();
        }

        private bool CheckWin()
        {
            int last = _board.Length - 1;
            if (_board[last] != -1) return false;
            for (int i = 0; i < last; i++)
                if (_board[i] != i) return false;
            return true;
        }

        private List<int> GetNeighbors(int pos)
        {
            var list = new List<int>(4);
            int row = pos / GridSize, col = pos % GridSize;
            if (row > 0)             list.Add(pos - GridSize);
            if (row < GridSize - 1)  list.Add(pos + GridSize);
            if (col > 0)             list.Add(pos - 1);
            if (col < GridSize - 1)  list.Add(pos + 1);
            return list;
        }

        private int GetNeighborInDir(int pos, Vector2 dir)
        {
            int row = pos / GridSize, col = pos % GridSize;
            int r = row, c = col;

            if      (dir.y >  0.5f) r--;   // swipe up   → move tile up
            else if (dir.y < -0.5f) r++;   // swipe down → move tile down
            else if (dir.x < -0.5f) c--;   // swipe left → move tile left
            else if (dir.x >  0.5f) c++;   // swipe right→ move tile right
            else return -1;

            if (r < 0 || r >= GridSize || c < 0 || c >= GridSize) return -1;
            return r * GridSize + c;
        }

        public Texture2D GetCurrentTexture()
        {
            // Return texture from first tile
            if (_tiles != null && _tiles.Length > 0 && _tiles[0] != null)
                return _tiles[0].GetTexture();
            return null;
        }
    }
}
