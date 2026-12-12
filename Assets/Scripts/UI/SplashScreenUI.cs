using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Slidoo
{
	public class SplashScreenUI : MonoBehaviour
	{
		[SerializeField]
		private float duration = 5f;

		[SerializeField]
		private Image loadingFill;

		[SerializeField]
		private Color trackColor = new Color(0.3f, 0.13f, 0.04f, 1f);

		[SerializeField]
		private Color fillColor = new Color(0.5f, 0.85f, 0.12f, 1f);

		[SerializeField]
		private TMP_Text loadingPercent;

		[SerializeField]
		[Min(0f)]
		private float completedHoldDuration = 1f;

		[SerializeField]
		[HideInInspector]
		private bool timingUpdated;

		[Header("Responsive loading layout")]
		[SerializeField]
		[Range(0.1f, 0.95f)]
		private float loadingWidth = 0.6f;

		[SerializeField]
		[Range(0.05f, 0.4f)]
		private float loadingBottom = 0.12f;

		[SerializeField]
		[Min(8f)]
		private float loadingHeight = 24f;

		private float _timer;

		private bool _done;

		private void LayoutLoading()
		{
			if (!(loadingFill == null))
			{
				RectTransform rectTransform = (RectTransform)loadingFill.transform.parent;
				RectTransform rectTransform2 = base.transform.parent as RectTransform;
				if (!(rectTransform2 == null))
				{
					Vector2 anchorMin = (rectTransform.anchorMax = new Vector2(0.5f, 0.5f));
					rectTransform.anchorMin = anchorMin;
					rectTransform.pivot = new Vector2(0.5f, 0.5f);
					rectTransform.sizeDelta = new Vector2(rectTransform2.rect.width * loadingWidth, loadingHeight);
					rectTransform.position = rectTransform2.TransformPoint(new Vector3(rectTransform2.rect.center.x, rectTransform2.rect.yMin + rectTransform2.rect.height * loadingBottom, 0f));
					rectTransform.rotation = rectTransform2.rotation;
					rectTransform.localScale = Vector3.one;
				}
			}
		}

		private void SetProgress(float progress)
		{
			RectTransform rectTransform = loadingFill.rectTransform;
			rectTransform.localScale = Vector3.one;
			rectTransform.localRotation = Quaternion.identity;
			rectTransform.pivot = new Vector2(0f, 0.5f);
			rectTransform.anchorMin = Vector2.zero;
			rectTransform.anchorMax = new Vector2(progress, 1f);
			rectTransform.offsetMin = new Vector2(4f, 4f);
			rectTransform.offsetMax = new Vector2(4f - 8f * progress, -4f);
			loadingPercent.text = $"{Mathf.FloorToInt(progress * 100f)}%";
		}

		public void EnsureLoadingBar()
		{
			if (loadingFill != null)
			{
				EnsurePercentage();
				LayoutLoading();
				return;
			}
			GameObject gameObject = new GameObject("LoadingBar", typeof(RectTransform), typeof(Image));
			gameObject.transform.SetParent(base.transform, worldPositionStays: false);
			RectTransform obj = (RectTransform)gameObject.transform;
			obj.anchorMin = new Vector2(0.2f, 0.12f);
			obj.anchorMax = new Vector2(0.8f, 0.12f);
			obj.sizeDelta = new Vector2(0f, 24f);
			gameObject.GetComponent<Image>().color = trackColor;
			gameObject.GetComponent<Image>().raycastTarget = false;
			GameObject gameObject2 = new GameObject("Fill", typeof(RectTransform), typeof(Image));
			gameObject2.transform.SetParent(gameObject.transform, worldPositionStays: false);
			RectTransform obj2 = (RectTransform)gameObject2.transform;
			obj2.anchorMin = Vector2.zero;
			obj2.anchorMax = Vector2.one;
			obj2.offsetMin = new Vector2(4f, 4f);
			obj2.offsetMax = new Vector2(-4f, -4f);
			loadingFill = gameObject2.GetComponent<Image>();
			loadingFill.color = fillColor;
			loadingFill.raycastTarget = false;
			EnsurePercentage();
		}

		private void EnsurePercentage()
		{
			if (!(loadingPercent != null))
			{
				GameObject gameObject = new GameObject("LoadingPercent", typeof(RectTransform), typeof(TextMeshProUGUI));
				gameObject.transform.SetParent(loadingFill.transform.parent, worldPositionStays: false);
				RectTransform obj = (RectTransform)gameObject.transform;
				Vector2 anchorMin = (obj.anchorMax = new Vector2(0.5f, 1f));
				obj.anchorMin = anchorMin;
				obj.anchoredPosition = new Vector2(0f, 32f);
				obj.sizeDelta = new Vector2(220f, 55f);
				loadingPercent = gameObject.GetComponent<TextMeshProUGUI>();
				loadingPercent.text = "0%";
				loadingPercent.fontSize = 36f;
				loadingPercent.alignment = TextAlignmentOptions.Center;
				loadingPercent.color = Color.white;
				loadingPercent.raycastTarget = false;
			}
		}

		private void OnEnable()
		{
			BeginLoading();
		}

		public void BeginLoading()
		{
			EnsureLoadingBar();
			LayoutLoading();
			SetProgress(0f);
			_timer = 0f;
			_done = false;
		}

		private void Update()
		{
			if (!_done)
			{
				_timer += Time.unscaledDeltaTime;
				LayoutLoading();
				SetProgress(Mathf.Clamp01(_timer / Mathf.Max(0.1f, duration)));
				if (_timer >= Mathf.Max(0.1f, duration) + completedHoldDuration)
				{
					_done = true;
					Advance();
				}
			}
		}

		private void Advance()
		{
			if (UIManager.Instance != null)
			{
				UIManager.Instance.ShowScreen(UIScreen.MainMenu);
			}
			else
			{
				Debug.LogError("[SplashScreenUI] UIManager not found in scene! Please run Slidoo → Build Scene from the menu bar.");
			}
		}
	}
}
