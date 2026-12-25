using System;
using System.Globalization;
using System.Linq;

namespace Slidoo
{
	public static class ChallengeRules
	{
		public static readonly MissionDefinition[] Daily = new MissionDefinition[10]
		{
			new MissionDefinition("Daily Solver", MissionMetric.Puzzles, 3, 10),
			new MissionDefinition("Speed Runner", MissionMetric.TimeWins, 1, 15),
			new MissionDefinition("Smart Slider", MissionMetric.MoveWins, 1, 15),
			new MissionDefinition("Perfect Player", MissionMetric.Perfect, 1, 10),
			new MissionDefinition("Memory Genius", MissionMetric.MemoryWins, 1, 15),
			new MissionDefinition("Star Collector", MissionMetric.Stars, 6, 10),
			new MissionDefinition("Hard Hero", MissionMetric.Hard, 1, 20),
			new MissionDefinition("Theme Explorer", MissionMetric.Themes, 2, 10),
			new MissionDefinition("Speed Expert", MissionMetric.TimeWins, 2, 25),
			new MissionDefinition("Marathon Starter", MissionMetric.MarathonRounds, 3, 25)
		};

		public static readonly MissionDefinition[] Weekly = new MissionDefinition[10]
		{
			new MissionDefinition("Puzzle Champion", MissionMetric.Puzzles, 20, 30),
			new MissionDefinition("Speed Champion", MissionMetric.TimeWins, 5, 40),
			new MissionDefinition("Move Genius", MissionMetric.MoveWins, 5, 40),
			new MissionDefinition("Memory King", MissionMetric.MemoryWins, 5, 40),
			new MissionDefinition("Marathon Hero", MissionMetric.MarathonWins, 1, 50),
			new MissionDefinition("Star Hunter", MissionMetric.Stars, 30, 25),
			new MissionDefinition("Master Solver", MissionMetric.Master, 5, 60),
			new MissionDefinition("Consistent Player", MissionMetric.DailySets, 5, 50),
			new MissionDefinition("Perfect Week", MissionMetric.Perfect, 10, 35),
			new MissionDefinition("Challenge Expert", MissionMetric.SpecialWins, 10, 60)
		};

		public static string Monday(string day)
		{
			DateTime dateTime = DateTime.ParseExact(day, "yyyy-MM-dd", CultureInfo.InvariantCulture);
			return dateTime.AddDays((0 - (dateTime.DayOfWeek + 6)) % 7).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
		}

		public static void Refresh(GameSaveData save, string today)
		{
			if (save.challenges == null)
			{
				save.challenges = new ChallengeSave();
			}
			ChallengeSave challenges = save.challenges;
			if (string.CompareOrdinal(today, challenges.day) > 0)
			{
				challenges.day = today;
				challenges.repeats = new int[4];
				challenges.daily = new MissionStats();
				challenges.dailyIds = Pick(today, 3);
				challenges.dailyPaid = new bool[3];
				challenges.dailyChest = false;
			}
			string text = Monday(today);
			if (string.CompareOrdinal(text, challenges.week) > 0)
			{
				challenges.week = text;
				challenges.weekly = new MissionStats();
				challenges.weeklyIds = Pick(text + "week", 5);
				challenges.weeklyPaid = new bool[5];
				challenges.weeklyChest = false;
			}
		}

		private static int Seed(string value)
		{
			int num = 17;
			foreach (char c in value)
			{
				num = num * 31 + c;
			}
			return num & 0x7FFFFFFF;
		}

		private static int[] Pick(string key, int count)
		{
			int[] array = Enumerable.Range(0, 10).ToArray();
			Random random = new Random(Seed(key));
			for (int num = 9; num > 0; num--)
			{
				int num2 = random.Next(num + 1);
				int num3 = array[num];
				array[num] = array[num2];
				array[num2] = num3;
			}
			if (count == 3 && array.Take(3).Sum((int id) => Daily[id].coins) > 70)
			{
				int num4 = Array.FindIndex(array, 3, (int id) => Daily[id].coins <= 15);
				int num5 = array[2];
				array[2] = array[num4];
				array[num4] = num5;
			}
			return array.Take(count).ToArray();
		}

		public static bool RecordPlay(GameSaveData save, ChallengeConfig config, string today)
		{
			Refresh(save, today);
			ChallengeSave challenges = save.challenges;
			if (string.CompareOrdinal(today, challenges.streakDay) <= 0)
			{
				return false;
			}
			bool flag = challenges.streakDay.Length > 0 && DateTime.ParseExact(challenges.streakDay, "yyyy-MM-dd", CultureInfo.InvariantCulture).AddDays(1.0).ToString("yyyy-MM-dd") == today;
			challenges.consecutiveStreakDays = ((!flag) ? 1 : (Math.Max(challenges.consecutiveStreakDays, challenges.streakLength) + 1));
			challenges.bestStreakDays = Math.Max(challenges.bestStreakDays, challenges.consecutiveStreakDays);
			challenges.streakLength = ((!flag) ? 1 : (challenges.streakLength % 7 + 1));
			challenges.streakDay = today;
			save.GrantCoins(config.streakCoins[challenges.streakLength - 1], dailyPopupTitle: $"Streak day {challenges.streakLength}");
			return true;
		}

		public static void RecordPuzzle(GameSaveData save, ChallengeConfig config, int difficulty, int image, int stars, bool usedPowerup, int special = -1, bool marathonRound = false, bool marathonWin = false)
		{
			ChallengeSave challenges = save.challenges;
			MissionStats[] array = new MissionStats[2] { challenges.daily, challenges.weekly };
			foreach (MissionStats missionStats in array)
			{
				missionStats.Add(MissionMetric.Puzzles);
				missionStats.Add(MissionMetric.Stars, stars);
				if (!usedPowerup)
				{
					missionStats.Add(MissionMetric.Perfect);
				}
				if (difficulty == 2)
				{
					missionStats.Add(MissionMetric.Hard);
				}
				if (difficulty == 3)
				{
					missionStats.Add(MissionMetric.Master);
				}
				int item = config.imageThemes[image];
				if (!missionStats.themes.Contains(item))
				{
					missionStats.themes.Add(item);
				}
				missionStats.values[7] = missionStats.themes.Count;
				if (special == 0)
				{
					missionStats.Add(MissionMetric.TimeWins);
				}
				if (special == 1)
				{
					missionStats.Add(MissionMetric.MoveWins);
				}
				if (special == 2)
				{
					missionStats.Add(MissionMetric.MemoryWins);
				}
				if (special >= 0 || marathonWin)
				{
					missionStats.Add(MissionMetric.SpecialWins);
				}
				if (marathonRound)
				{
					missionStats.Add(MissionMetric.MarathonRounds);
				}
				if (marathonWin)
				{
					missionStats.Add(MissionMetric.MarathonWins);
				}
			}
			GrantMissions(save);
		}

		private static void GrantMissions(GameSaveData save)
		{
			ChallengeSave challenges = save.challenges;
			for (int i = 0; i < challenges.dailyIds.Length; i++)
			{
				MissionDefinition missionDefinition = Daily[challenges.dailyIds[i]];
				if (!challenges.dailyPaid[i] && challenges.daily.values[(int)missionDefinition.metric] >= missionDefinition.target)
				{
					challenges.dailyPaid[i] = true;
					save.GrantCoins(missionDefinition.coins);
				}
			}
			if (challenges.dailyIds.Length == 3 && !challenges.dailyChest && challenges.dailyPaid.All((bool x) => x))
			{
				challenges.dailyChest = true;
				save.GrantCoins(20);
				GrantPowerup(save, Seed(challenges.day) % 5);
				challenges.weekly.Add(MissionMetric.DailySets);
			}
			for (int num = 0; num < challenges.weeklyIds.Length; num++)
			{
				MissionDefinition missionDefinition2 = Weekly[challenges.weeklyIds[num]];
				if (!challenges.weeklyPaid[num] && challenges.weekly.values[(int)missionDefinition2.metric] >= missionDefinition2.target)
				{
					challenges.weeklyPaid[num] = true;
					save.GrantCoins(missionDefinition2.coins);
				}
			}
			if (challenges.weeklyIds.Length == 5 && !challenges.weeklyChest && challenges.weeklyPaid.All((bool x) => x))
			{
				challenges.weeklyChest = true;
				save.GrantCoins(80);
				GrantPowerup(save, Seed(challenges.week) % 5);
				GrantPowerup(save, (Seed(challenges.week) + 1) % 5);
			}
		}

		private static void GrantPowerup(GameSaveData save, int type)
		{
			switch (type)
			{
			case 0:
				save.economy.undoStock++;
				break;
			case 1:
				save.economy.previewStock++;
				break;
			case 2:
				save.economy.hintStock++;
				break;
			case 3:
				save.economy.swapStock++;
				break;
			case 4:
				save.economy.fixStock++;
				break;
			}
		}

		public static bool WinSingle(GameSaveData save, ChallengeConfig config, string runId, int moves, float time, bool usedPowerup, string verifiedWeek = null)
		{
			ChallengeSave challenges = save.challenges;
			ChallengeRun run = challenges.run;
			if (run == null || !run.active || run.id != runId || run.kind < 0 || run.kind > 2)
			{
				return false;
			}
			int num = run.kind * 4 + run.difficulty;
			LeaderboardPoints.Challenge(save, num, moves, time, verifiedWeek);
			int num2 = 0;
			if (!challenges.firstWins[num])
			{
				challenges.firstWins[num] = true;
				num2 = config.Tier((ChallengeKind)run.kind, run.difficulty).reward;
			}
			else if (challenges.repeats[run.kind] < config.dailyRepeatLimit)
			{
				challenges.repeats[run.kind]++;
				num2 = config.repeatCoins;
			}
			save.GrantCoins(num2);
			run.active = false;
			RecordBest(challenges, num, moves, time);
			RecordPuzzle(save, config, run.difficulty, run.imageIndex, 0, usedPowerup, run.kind);
			return true;
		}

		public static bool WinRound(GameSaveData save, ChallengeConfig config, string runId, int round, int moves, float time, bool usedPowerup, string verifiedWeek = null)
		{
			ChallengeSave challenges = save.challenges;
			ChallengeRun run = challenges.run;
			if (run == null || !run.active || run.id != runId || run.kind != 3 || run.round != round || run.roundFinished)
			{
				return false;
			}
			if (round == 4) LeaderboardPoints.Challenge(save, 12, run.totalMoves + moves, run.totalTime + time, verifiedWeek);
			int num = 0;
			if (!run.repeatMarathon)
			{
				if (!challenges.firstMarathonRounds[round])
				{
					challenges.firstMarathonRounds[round] = true;
					num = config.marathon[round].reward;
				}
				if (round == 4 && !challenges.firstWins[12])
				{
					challenges.firstWins[12] = true;
					num += config.marathonBonus;
				}
			}
			else
			{
				if (!run.rewardSlotChecked)
				{
					run.rewardSlotChecked = true;
					run.rewardSlot = challenges.repeats[3] < config.dailyRepeatLimit;
					if (run.rewardSlot)
					{
						challenges.repeats[3]++;
					}
				}
				if (run.rewardSlot)
				{
					num = config.marathonRepeatRounds[round] + ((round == 4) ? config.marathonRepeatBonus : 0);
				}
			}
			save.GrantCoins(num);
			run.roundFinished = true;
			run.totalMoves += moves;
			run.totalTime += time;
			if (round == 4)
			{
				run.active = false;
				RecordBest(challenges, 12, run.totalMoves, run.totalTime);
			}
			int difficulty = ((round < 2) ? 1 : ((round < 4) ? 2 : 3));
			RecordPuzzle(save, config, difficulty, run.imageIndex, 0, usedPowerup, -1, marathonRound: true, round == 4);
			return true;
		}

		private static void RecordBest(ChallengeSave c, int key, int moves, float time)
		{
			if (c.bestMoves[key] == 0 || moves < c.bestMoves[key])
			{
				c.bestMoves[key] = moves;
			}
			if (c.bestTimes[key] == 0f || time < c.bestTimes[key])
			{
				c.bestTimes[key] = time;
			}
		}
	}
}
