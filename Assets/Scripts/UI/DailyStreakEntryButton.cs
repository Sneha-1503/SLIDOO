using UnityEngine;
using UnityEngine.UI;

namespace Slidoo
{
	[RequireComponent(typeof(Button))]
	public class DailyStreakEntryButton : MonoBehaviour
	{
		private void Start()
		{
			GetComponent<Button>().onClick.AddListener(delegate
			{
				UIManager.Instance.ShowDailyStreak();
			});
		}
	}
}
