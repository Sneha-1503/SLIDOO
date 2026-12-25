using System;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Slidoo
{
	public class DailyStreakPopupUI : MonoBehaviour
	{
		[SerializeField]
		private RectTransform panel;

		[SerializeField]
		private Button closeButton;

		[SerializeField]
		private Button playButton;

		[SerializeField]
		private TMP_Text status;

		[SerializeField]
		private TMP_Text[] dayLabels;

		[SerializeField]
		private Image[] dayCards;

		[SerializeField]
		private Color earnedColor = new Color(0.5216f, 0.7882f, 0.1569f);

		[SerializeField]
		private Color todayColor = new Color(1f, 0.7451f, 0.0941f);

		[SerializeField]
		private Color upcomingColor = new Color(1f, 0.8863f, 0.7098f);

		[SerializeField]
		private bool fitToScreen = true;

		[SerializeField]
		private TMP_Text streakHeading;

		[SerializeField]
		private TMP_Text milestoneProgress;

		[SerializeField]
		private TMP_Text nextMilestone;

		[SerializeField]
		private Image progressFill;

		[SerializeField]
		private Image streakFlame;

		[SerializeField]
		private Sprite activeFlameSprite;

		[SerializeField]
		private Sprite brokenFlameSprite;

		[SerializeField]
		private Image[] milestoneBadges;

		[SerializeField]
		private GameObject[] milestoneHighlights;

		[SerializeField, Range(.2f, 1f)] private float badgeRevealSeconds = .42f;
		private Transform[] revealTargets;
		private Vector3[] baseScales;
		private float revealStart;

		private static readonly int[] MilestoneDays = new int[5] { 7, 30, 90, 180, 365 };

		private static readonly string[] MilestoneNames = new string[5] { "Perfect Week", "Perfect Month", "Puzzle Pro", "Unstoppable", "SLIDOO Legend" };

		private void Start()
		{
			closeButton.onClick.AddListener(delegate
			{
				UIManager.Instance.HideDailyStreak();
			});
			playButton.onClick.AddListener(delegate
			{
				UIManager.Instance.HideDailyStreak();
				UIManager.Instance.ShowScreen(UIScreen.ModeSelect);
			});
		}

		private void OnEnable()
		{
			if (!(SaveManager.Instance == null))
			{
				SaveManager.Instance.RefreshDaily();
				SaveManager.Instance.OnDataSaved += Refresh;
				Refresh();
				if (SaveManager.Instance.Data.worldMeta?.reducedMotion != true)
				{
					var icons = streakHeading ? milestoneBadges : dayCards;
					if (icons == null) return;
					revealTargets = Array.ConvertAll(icons, icon => icon ? icon.transform : null);
					baseScales = Array.ConvertAll(revealTargets, item => item ? item.localScale : Vector3.one);
					revealStart = Time.unscaledTime;
					AnimateBadges();
				}
			}
		}

		private void OnDisable()
		{
			RestoreBadges();
			if (SaveManager.Instance != null)
			{
				SaveManager.Instance.OnDataSaved -= Refresh;
			}
		}

		private void LateUpdate()
		{
			AnimateBadges();
			if (SaveManager.Instance != null && !SaveManager.Instance.DailyRewardsReady && status != null)
			{
				status.text = "Connect to verify today's reward. Your puzzle progress is saved.";
			}
			if (fitToScreen)
			{
				Vector2 size = ((RectTransform)base.transform).rect.size;
				panel.localScale = Vector3.one * Mathf.Min(size.x * 0.94f / panel.rect.width, size.y * 0.94f / panel.rect.height);
			}
		}

		private void AnimateBadges()
		{
			if (revealTargets == null) return;
			float elapsed = Time.unscaledTime - revealStart;
			for (int i = 0; i < revealTargets.Length; i++)
			{
				if (!revealTargets[i]) continue;
				float t = Mathf.Clamp01((elapsed - i * .065f) / Mathf.Max(.2f, badgeRevealSeconds));
				float u = 1 - t;
				revealTargets[i].localScale = baseScales[i] * (1 + u * u * (1.6f - 2.4f * u));
			}
			if (elapsed >= badgeRevealSeconds + revealTargets.Length * .065f) RestoreBadges();
		}

		private void RestoreBadges()
		{
			if (revealTargets == null) return;
			for (int i = 0; i < revealTargets.Length; i++)
				if (revealTargets[i]) revealTargets[i].localScale = baseScales[i];
			revealTargets = null;
			baseScales = null;
		}

		private void Refresh()
		{
			SaveManager instance = SaveManager.Instance;
			ChallengeSave challenges = instance.Data.challenges;
			bool flag = challenges.streakDay == SaveManager.Today;
			DateTime result;
			bool flag2 = DateTime.TryParseExact(challenges.streakDay, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out result) && result.AddDays(1.0).ToString("yyyy-MM-dd") == SaveManager.Today;
			if (streakHeading != null)
			{
				int num = ((flag || flag2) ? Math.Max(challenges.consecutiveStreakDays, challenges.streakLength) : 0);
				if (!instance.DailyRewardsReady)
				{
					num = Math.Max(challenges.consecutiveStreakDays, challenges.streakLength);
				}
				int best = Math.Max(challenges.bestStreakDays, Math.Max(challenges.consecutiveStreakDays, challenges.streakLength));
				streakHeading.text = $"{num} DAY STREAK";
				if (streakFlame != null)
				{
					streakFlame.sprite = ((num > 0) ? activeFlameSprite : brokenFlameSprite);
				}
				int num2 = Array.FindIndex(MilestoneDays, (int target) => target > best);
				for (int num3 = 0; num3 < MilestoneDays.Length; num3++)
				{
					milestoneHighlights[num3].SetActive(value: true);
					Image component = milestoneHighlights[num3].GetComponent<Image>();
					if (component != null)
					{
						component.enabled = num3 == num2;
					}
					milestoneBadges[num3].gameObject.SetActive(value: true);
					milestoneBadges[num3].enabled = true;
					milestoneBadges[num3].color = ((best >= MilestoneDays[num3]) ? Color.white : new Color(0.72f, 0.72f, 0.72f, 0.7f));
				}
				if (num2 < 0)
				{
					nextMilestone.text = "SLIDOO Legend — All milestones unlocked!";
					milestoneProgress.text = $"{num} days • Keep your streak going!";
					progressFill.fillAmount = 1f;
				}
				else
				{
					int num4 = MilestoneDays[num2];
					nextMilestone.text = "Next milestone: " + MilestoneNames[num2];
					milestoneProgress.text = $"{num} / {num4} days — {Math.Max(0, num4 - num)} days to go!";
					progressFill.fillAmount = Mathf.Clamp01((float)num / (float)num4);
				}
				status.text = (flag ? "Today's play recorded. Come back tomorrow!" : "Make one move in any puzzle today to continue your streak.");
			}
			else
			{
				int num5 = (flag ? challenges.streakLength : ((flag2 && challenges.streakLength < 7) ? challenges.streakLength : 0));
				int num6 = (flag ? (-1) : num5);
				for (int num7 = 0; num7 < 7; num7++)
				{
					dayLabels[num7].text = $"Day {num7 + 1}   {instance.ChallengeConfig.streakCoins[num7]} coins" + ((num7 < num5) ? "   Earned" : ((num7 == num6) ? "   Today" : ""));
					dayCards[num7].color = ((num7 < num5) ? earnedColor : ((num7 == num6) ? todayColor : upcomingColor));
				}
				status.text = (flag ? "Today's reward is saved. Come back tomorrow!" : "Play any puzzle and make one move to earn \n today's reward. Winning is not required.");
			}
		}
	}
}
