using UnityEngine;
using UnityEngine.UI;

namespace Slidoo
{
	public class QuitPopupUI : MonoBehaviour
	{
		[SerializeField]
		private Button quitButton;

		[SerializeField]
		private Button cancelButton;

		private void Start()
		{
			quitButton.onClick.AddListener(OnQuit);
			cancelButton.onClick.AddListener(OnCancel);
		}

		public void Show()
		{
			base.gameObject.SetActive(value: true);
		}

		private void OnQuit()
		{
			AudioManager.Instance.PlayButtonClick();
			Application.Quit();
		}

		private void OnCancel()
		{
			AudioManager.Instance.PlayButtonClick();
			base.gameObject.SetActive(value: false);
		}
	}
}
