using System;
using System.Collections.Generic;

namespace Slidoo
{
	[Serializable]
	public class ChallengeConfig
	{
		public ChallengeTier[] timeRush = new ChallengeTier[4]
		{
			new ChallengeTier(4, 15, 25, 120, 0, 0, 0, 10),
			new ChallengeTier(4, 30, 40, 100, 0, 0, 0, 20),
			new ChallengeTier(5, 50, 65, 150, 0, 0, 0, 30),
			new ChallengeTier(6, 70, 85, 180, 0, 0, 0, 50)
		};

		public ChallengeTier[] moveMaster = new ChallengeTier[4]
		{
			new ChallengeTier(4, 20, 25, 0, 35, 0, 0, 10),
			new ChallengeTier(4, 35, 40, 0, 50, 0, 0, 20),
			new ChallengeTier(5, 60, 70, 0, 80, 0, 0, 35),
			new ChallengeTier(6, 75, 80, 0, 90, 0, 0, 60)
		};

		public ChallengeTier[] memoryMaster = new ChallengeTier[4]
		{
			new ChallengeTier(4, 15, 25, 0, 0, 20, 0, 10),
			new ChallengeTier(4, 30, 40, 0, 0, 15, 0, 25),
			new ChallengeTier(5, 50, 65, 0, 0, 10, 25, 40),
			new ChallengeTier(6, 70, 85, 0, 0, 5, 50, 60)
		};

		public ChallengeTier[] marathon = new ChallengeTier[5]
		{
			new ChallengeTier(4, 20, 25, 0, 0, 0, 0, 10),
			new ChallengeTier(4, 20, 25, 120, 0, 0, 0, 10),
			new ChallengeTier(5, 60, 70, 0, 80, 0, 0, 15),
			new ChallengeTier(5, 50, 65, 0, 0, 10, 25, 15),
			new ChallengeTier(6, 75, 80, 180, 90, 0, 0, 20)
		};

		public int repeatCoins = 10;

		public int dailyRepeatLimit = 3;

		public int marathonBonus = 20;

		public int[] marathonRepeatRounds = new int[5] { 3, 3, 5, 5, 7 };

		public int marathonRepeatBonus = 7;

		public int[] streakCoins = new int[7] { 10, 10, 15, 15, 20, 25, 40 };

		public int[] imageThemes = new int[30]
		{
			0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
			0, 0, 0, 0, 0, 1, 1, 1, 1, 1,
			1, 1, 1, 1, 1, 1, 1, 1, 1, 1
		};

		public ChallengeTier Tier(ChallengeKind kind, int difficulty, int round = 0)
		{
			return kind switch
			{
				ChallengeKind.MoveMaster => moveMaster[difficulty], 
				ChallengeKind.TimeRush => timeRush[difficulty], 
				ChallengeKind.Marathon => marathon[round], 
				_ => memoryMaster[difficulty], 
			};
		}
	}
}

namespace Slidoo
{
	public enum ChallengeKind
	{
		TimeRush,
		MoveMaster,
		MemoryMaster,
		Marathon
	}
}


namespace Slidoo
{
	[Serializable]
	public class ChallengeRun
	{
		public string id;

		public int kind;

		public int difficulty;

		public int round;

		public int lives = 3;

		public int seed;

		public int imageIndex;

		public int totalMoves;

		public float totalTime;

		public bool active = true;

		public bool repeatMarathon;

		public bool rewardSlotChecked;

		public bool rewardSlot;

		public bool roundFinished;
	}
}


namespace Slidoo
{
	[Serializable]
	public class ChallengeSave
	{
		public string day = "";

		public string week = "";

		public string streakDay = "";

		public int streakLength;

		public int consecutiveStreakDays;

		public int bestStreakDays;

		public bool[] firstWins = new bool[13];

		public bool[] firstMarathonRounds = new bool[5];

		public int[] repeats = new int[4];

		public int[] dailyIds = new int[0];

		public int[] weeklyIds = new int[0];

		public bool[] dailyPaid = new bool[3];

		public bool[] weeklyPaid = new bool[5];

		public bool dailyChest;

		public bool weeklyChest;

		public MissionStats daily = new MissionStats();

		public MissionStats weekly = new MissionStats();

		public ChallengeRun run;

		public int[] bestMoves = new int[13];

		public float[] bestTimes = new float[13];
	}
}


namespace Slidoo
{
	[Serializable]
	public class ChallengeTier
	{
		public int board;

		public int minimum;

		public int maximum;

		public int seconds;

		public int moveLimit;

		public int previewSeconds;

		public int hiddenPercent;

		public int reward;

		public ChallengeTier(int b, int lo, int hi, int time, int moves, int preview, int hidden, int coins)
		{
			board = b;
			minimum = lo;
			maximum = hi;
			seconds = time;
			moveLimit = moves;
			previewSeconds = preview;
			hiddenPercent = hidden;
			reward = coins;
		}
	}
}

namespace Slidoo
{
	public class MissionDefinition
	{
		public string name;

		public MissionMetric metric;

		public int target;

		public int coins;

		public MissionDefinition(string n, MissionMetric m, int t, int c)
		{
			name = n;
			metric = m;
			target = t;
			coins = c;
		}
	}
}

namespace Slidoo
{
	public enum MissionMetric
	{
		Puzzles,
		TimeWins,
		MoveWins,
		MemoryWins,
		Perfect,
		Stars,
		Hard,
		Themes,
		MarathonRounds,
		MarathonWins,
		Master,
		DailySets,
		SpecialWins
	}
}


namespace Slidoo
{
	[Serializable]
	public class MissionStats
	{
		public int[] values = new int[13];

		public List<int> themes = new List<int>();

		public void Add(MissionMetric metric, int amount = 1)
		{
			values[(int)metric] += amount;
		}
	}
}
