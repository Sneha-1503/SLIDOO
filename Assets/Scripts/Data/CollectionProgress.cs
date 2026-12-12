using System;

namespace Slidoo
{
	public static class CollectionProgress
	{
		public static string ImagePath(int levelIndex)
		{
			if (levelIndex < 0 || levelIndex >= 30)
			{
				throw new ArgumentOutOfRangeException("levelIndex");
			}
			return $"Puzzles/puzzle_{levelIndex + 1:D2}";
		}

		public static bool IsColored(GameSaveData save, int levelIndex, int mode)
		{
			if (save != null && save.modes != null && mode >= 0 && mode < save.modes.Length && save.modes[mode]?.levels != null && levelIndex >= 0 && levelIndex < save.modes[mode].levels.Length && save.modes[mode].levels[levelIndex] != null)
			{
				return save.modes[mode].levels[levelIndex].stars > 0;
			}
			return false;
		}

		public static int CompletedModes(GameSaveData save, int levelIndex)
		{
			int num = 0;
			for (int i = 0; i < 4; i++)
			{
				if (IsColored(save, levelIndex, i))
				{
					num++;
				}
			}
			return num;
		}
	}
}
