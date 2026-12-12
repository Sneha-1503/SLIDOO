using System;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Slidoo
{
	public class ChallengeHubUI : MonoBehaviour
	{
		[SerializeField]
		private RectTransform panel;

		[SerializeField]
		private Button closeButton;

		[SerializeField]
		private Button modesTab;

		[SerializeField]
		private Button dailyTab;

		[SerializeField]
		private Button weeklyTab;

		[SerializeField]
		private GameObject modesPage;

		[SerializeField]
		private GameObject dailyPage;

		[SerializeField]
		private GameObject weeklyPage;

		[SerializeField]
		private Button[] difficultyButtons;

		[SerializeField]
		private Button[] launchButtons;

		[SerializeField]
		private TMP_Text[] launchLabels;

		[SerializeField]
		private TMP_Text[] dailyRows;

		[SerializeField]
		private TMP_Text[] weeklyRows;

		[SerializeField]
		private TMP_Text wallet;

		[SerializeField]
		private TMP_Text dailyChest;

		[SerializeField]
		private TMP_Text weeklyChest;

		[SerializeField]
		private TMP_Text streak;

		[SerializeField]
		private bool fitToScreen = true;

		[SerializeField]
		[HideInInspector]
		private bool cardLayoutInstalled;

		[SerializeField]
		[HideInInspector]
		private int cardLayoutVersion;

		[Header("Challenge cards")]
		[SerializeField]
		private TMP_Text[] rewardLabels;

		[SerializeField]
		private RectTransform[] dailyProgress;

		[SerializeField]
		private RectTransform[] weeklyProgress;

		[SerializeField]
		private Button helpButton;

		[SerializeField]
		private Button helpCloseButton;

		[SerializeField]
		private GameObject helpPage;

		[Header("Difficulty selection")]
		[SerializeField]
		private Color selectedDifficultyColor = new Color(1f, 0.86f, 0.35f, 1f);

		[SerializeField]
		private Color selectedOutlineColor = new Color(1f, 0.9f, 0.25f, 1f);

		private int difficulty;

		private void Start()
		{
			closeButton.onClick.AddListener(delegate
			{
				UIManager.Instance.HideChallenges();
			});
			modesTab.onClick.AddListener(delegate
			{
				Page(0);
			});
			dailyTab.onClick.AddListener(delegate
			{
				Page(1);
			});
			weeklyTab.onClick.AddListener(delegate
			{
				Page(2);
			});
			if (helpPage != null && helpPage.TryGetComponent<Image>(out var component))
			{
				component.raycastTarget = true;
			}
			if (helpButton != null)
			{
				helpButton.onClick.AddListener(delegate
				{
					helpPage.SetActive(value: true);
				});
			}
			if (helpCloseButton != null)
			{
				helpCloseButton.onClick.AddListener(delegate
				{
					helpPage.SetActive(value: false);
				});
			}
			for (int num = 0; num < difficultyButtons.Length; num++)
			{
				int index = num;
				difficultyButtons[num].onClick.AddListener(delegate
				{
					difficulty = index;
					Refresh();
				});
			}
			for (int num2 = 0; num2 < launchButtons.Length; num2++)
			{
				ChallengeKind kind = (ChallengeKind)num2;
				launchButtons[num2].onClick.AddListener(delegate
				{
					ChallengeRuntime.Instance.StartChallenge(kind, difficulty);
				});
			}
		}

		private void OnEnable()
		{
			if (!(SaveManager.Instance == null))
			{
				SaveManager.Instance.RefreshDaily();
				SaveManager.Instance.OnDataSaved += Refresh;
				Page(0);
				Refresh();
			}
		}

		private void OnDisable()
		{
			if (SaveManager.Instance != null)
			{
				SaveManager.Instance.OnDataSaved -= Refresh;
			}
		}

		private void LateUpdate()
		{
			if (fitToScreen)
			{
				Vector2 size = ((RectTransform)base.transform).rect.size;
				panel.localScale = Vector3.one * Mathf.Min(size.x * 0.94f / panel.rect.width, size.y * 0.94f / panel.rect.height);
			}
		}

		private void Page(int index)
		{
			modesPage.SetActive(index == 0);
			dailyPage.SetActive(index == 1);
			weeklyPage.SetActive(index == 2);
			if (helpPage != null)
			{
				helpPage.SetActive(value: false);
			}
			Button[] array = new Button[3] { modesTab, dailyTab, weeklyTab };
			for (int i = 0; i < array.Length; i++)
			{
				Outline component = array[i].GetComponent<Outline>();
				if (component != null)
				{
					component.enabled = i == index;
				}
			}
		}

		private void Refresh()
		{
			SaveManager instance = SaveManager.Instance;
			ChallengeSave challenges = instance.Data.challenges;
			ChallengeConfig challengeConfig = instance.ChallengeConfig;
			wallet.text = HudNumber.Format(instance.Data.coins);
			for (int i = 0; i < difficultyButtons.Length; i++)
			{
				Button obj = difficultyButtons[i];
				bool flag = i == difficulty;
				obj.interactable = true;
				ColorBlock colors = obj.colors;
				colors.normalColor = (flag ? selectedDifficultyColor : Color.white);
				colors.highlightedColor = (flag ? selectedDifficultyColor : Color.white);
				colors.selectedColor = colors.normalColor;
				obj.colors = colors;
				Graphic targetGraphic = obj.targetGraphic;
				if (!(targetGraphic == null))
				{
					Outline outline = targetGraphic.GetComponent<Outline>();
					if (outline == null)
					{
						outline = targetGraphic.gameObject.AddComponent<Outline>();
					}
					outline.effectColor = selectedOutlineColor;
					outline.effectDistance = new Vector2(3f, -3f);
					outline.enabled = flag;
				}
			}
			string[] array = new string[3] { "Time Rush", "Move Master", "Memory Master" };
			for (int j = 0; j < 3; j++)
			{
				ChallengeTier challengeTier = challengeConfig.Tier((ChallengeKind)j, difficulty);
				int num = ((!challenges.firstWins[j * 4 + difficulty]) ? challengeTier.reward : ((challenges.repeats[j] < challengeConfig.dailyRepeatLimit) ? challengeConfig.repeatCoins : 0));
				string text = j switch
				{
					1 => $"{challengeTier.moveLimit} moves", 
					0 => $"{challengeTier.seconds}s", 
					_ => $"Preview {challengeTier.previewSeconds}s" + ((challengeTier.hiddenPercent > 0) ? $"\n{challengeTier.hiddenPercent}% tiles hidden" : ""), 
				};
				launchLabels[j].text = (cardLayoutInstalled ? $"{challengeTier.board} x {challengeTier.board}  |  {text}" : $"{array[j]}\n{challengeTier.board}x{challengeTier.board} | {text} | {num} coins");
				if (cardLayoutInstalled && j == 2 && challengeTier.hiddenPercent > 0)
				{
					launchLabels[j].text = "<size=85%>" + launchLabels[j].text + "</size>";
				}
				if (rewardLabels != null && j < rewardLabels.Length)
				{
					rewardLabels[j].text = num.ToString();
				}
			}
			launchLabels[3].text = (cardLayoutInstalled ? "5 rounds  |  3 lives" : "Puzzle Marathon\n5 rounds | 3 lives");
			if (rewardLabels != null && rewardLabels.Length > 3)
			{
				int num2 = 0;
				if (!challenges.firstWins[12])
				{
					num2 = challengeConfig.marathonBonus;
					ChallengeTier[] marathon = challengeConfig.marathon;
					foreach (ChallengeTier challengeTier2 in marathon)
					{
						num2 += challengeTier2.reward;
					}
				}
				else if (challenges.repeats[3] < challengeConfig.dailyRepeatLimit)
				{
					num2 = challengeConfig.marathonRepeatBonus;
					int[] marathonRepeatRounds = challengeConfig.marathonRepeatRounds;
					foreach (int num3 in marathonRepeatRounds)
					{
						num2 += num3;
					}
				}
				rewardLabels[3].text = num2.ToString();
			}
			Rows(dailyRows, ChallengeRules.Daily, challenges.dailyIds, challenges.daily, challenges.dailyPaid, dailyProgress);
			Rows(weeklyRows, ChallengeRules.Weekly, challenges.weeklyIds, challenges.weekly, challenges.weeklyPaid, weeklyProgress);
			dailyChest.text = "DAILY TREASURE\n20 coins + 1 power-up\n" + (challenges.dailyChest ? "Collected!" : "Finish all 3 missions to collect.");
			weeklyChest.text = "WEEKLY TREASURE\n80 coins + 2 power-ups\n" + (challenges.weeklyChest ? "Collected!" : "Finish all 5 missions to collect.");
			StringBuilder stringBuilder = new StringBuilder("Play streak: ");
			stringBuilder.Append((challenges.streakDay == SaveManager.Today) ? $"Day {challenges.streakLength} rewarded" : "Play today to earn your reward");
			streak.text = stringBuilder.ToString();
		}

		private static void Rows(TMP_Text[] rows, MissionDefinition[] definitions, int[] ids, MissionStats stats, bool[] paid, RectTransform[] bars)
		{
			for (int i = 0; i < rows.Length; i++)
			{
				if (i >= ids.Length)
				{
					rows[i].text = "Connect to load today's missions";
					continue;
				}
				MissionDefinition missionDefinition = definitions[ids[i]];
				int num = Math.Min(missionDefinition.target, stats.values[(int)missionDefinition.metric]);
				rows[i].text = $"<b>{missionDefinition.name}</b>  +{missionDefinition.coins} coins\n{Objective(missionDefinition.metric)}\n{num} / {missionDefinition.target}" + (paid[i] ? "  |  Collected" : "");
				if (bars != null && i < bars.Length && bars[i] != null)
				{
					bars[i].anchorMax = new Vector2(Mathf.Clamp01((float)num / (float)missionDefinition.target), 1f);
				}
			}
		}

		private static string Objective(MissionMetric metric)
		{
			return metric switch
			{
				MissionMetric.Puzzles => "Puzzles solved", 
				MissionMetric.TimeWins => "Time Rush wins", 
				MissionMetric.MoveWins => "Move Master wins", 
				MissionMetric.MemoryWins => "Memory Master wins", 
				MissionMetric.Perfect => "Solved without power-ups", 
				MissionMetric.Stars => "Campaign stars collected", 
				MissionMetric.Hard => "Hard puzzles solved", 
				MissionMetric.Themes => "Different image themes", 
				MissionMetric.MarathonRounds => "Marathon rounds cleared", 
				MissionMetric.MarathonWins => "Full marathons cleared", 
				MissionMetric.Master => "Master puzzles solved", 
				MissionMetric.DailySets => "Days with all daily missions done", 
				_ => "Special challenges won", 
			};
		}
	}
}
