using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Slidoo
{
	[RequireComponent(typeof(RawImage))]
	public class Tile : MonoBehaviour, IPointerDownHandler, IEventSystemHandler, IPointerUpHandler, IBeginDragHandler, IDragHandler, IEndDragHandler
	{
		private const float MIN_SWIPE_PX = 20f;

		private RawImage _img;

		private Texture2D sourceTexture;
		private Color initialColor;
		private bool initialRaycast;

		private Vector2 _pointerDown;

		private ControlType gestureControl;

		private int? pointerId;

		private bool draggingTile;

		private bool movedPointer;

		private Vector2 dragStart;

		private Vector2 dragOrigin;

		private Vector2 dropPoint;

		private RectTransform tileRect;

		public int TileIndex { get; private set; }

		private void Awake()
		{
			_img = GetComponent<RawImage>();
			initialColor = _img.color;
			initialRaycast = _img.raycastTarget;
		}

		public void Initialize(int tileIndex, Texture2D texture, Rect uvRect)
		{
			// A previous round may have hidden this tile or animated the last piece.
			draggingTile = movedPointer = false;
			pointerId = null;
			_img.color = initialColor;
			_img.raycastTarget = initialRaycast;
			TileIndex = tileIndex;
			sourceTexture = texture;
			_img.texture = texture;
			_img.uvRect = uvRect;
		}

		public Texture2D GetTexture()
		{
			return sourceTexture;
		}

		public void OnPointerDown(PointerEventData e)
		{
			if (e.button == PointerEventData.InputButton.Left && !pointerId.HasValue)
			{
				pointerId = e.pointerId;
				_pointerDown = e.position;
				movedPointer = false;
				gestureControl = (ControlType)SaveManager.Instance.Data.controlType;
				if (ChallengeRuntime.Instance != null && ChallengeRuntime.Instance.Active && gestureControl == ControlType.Drag)
				{
					gestureControl = ControlType.Tap;
				}
			}
		}

		public void OnPointerUp(PointerEventData e)
		{
			if (pointerId != e.pointerId)
			{
				return;
			}
			if (BoardManager.Instance.SelectingPowerup)
			{
				BoardManager.Instance.SelectPowerupTile(TileIndex);
				pointerId = null;
				return;
			}
			if (gestureControl == ControlType.Drag)
			{
				OnDrag(e);
				FinishDrag();
			}
			else
			{
				Vector2 d = e.position - _pointerDown;
				if (gestureControl == ControlType.Tap && !movedPointer && d.magnitude < 20f)
				{
					BoardManager.Instance.TryTapTile(TileIndex);
				}
				else if (gestureControl == ControlType.Swipe && d.magnitude >= 20f)
				{
					BoardManager.Instance.TryMoveTile(TileIndex, CardinalDir(d));
				}
			}
			pointerId = null;
		}

		public void OnBeginDrag(PointerEventData e)
		{
			if (pointerId == e.pointerId && !BoardManager.Instance.SelectingPowerup)
			{
				movedPointer = true;
				if (gestureControl == ControlType.Drag)
				{
					tileRect = (RectTransform)base.transform;
					RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)tileRect.parent, _pointerDown, e.pressEventCamera, out dragStart);
					draggingTile = BoardManager.Instance.BeginTileDrag(TileIndex, out dragOrigin);
				}
			}
		}

		public void OnDrag(PointerEventData e)
		{
			if (pointerId == e.pointerId && draggingTile)
			{
				RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)tileRect.parent, e.position, e.pressEventCamera, out var localPoint);
				dropPoint = localPoint;
				tileRect.anchoredPosition = dragOrigin + localPoint - dragStart;
			}
		}

		public void OnEndDrag(PointerEventData e)
		{
			if (pointerId == e.pointerId)
			{
				OnDrag(e);
				FinishDrag();
				pointerId = null;
			}
		}

		private void FinishDrag()
		{
			if (draggingTile)
			{
				draggingTile = false;
				BoardManager.Instance.EndTileDrag(TileIndex, dropPoint);
			}
		}

		private void OnDisable()
		{
			if (draggingTile && BoardManager.Instance != null)
			{
				BoardManager.Instance.EndTileDrag(TileIndex, Vector2.zero, cancel: true);
			}
			draggingTile = false;
			pointerId = null;
		}

		private static Vector2 CardinalDir(Vector2 d)
		{
			if (Mathf.Abs(d.x) >= Mathf.Abs(d.y))
			{
				if (!(d.x > 0f))
				{
					return Vector2.left;
				}
				return Vector2.right;
			}
			if (!(d.y > 0f))
			{
				return Vector2.down;
			}
			return Vector2.up;
		}
	}
}
