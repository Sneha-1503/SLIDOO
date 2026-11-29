using System;

namespace Slidoo
{
    // Level index is also the permanent collection image index, shared by all modes.
    public static class CollectionProgress
    {
        public static string ImagePath(int levelIndex)
        {
            if (levelIndex < 0 || levelIndex >= ModeConfig.LevelsPerMode)
                throw new ArgumentOutOfRangeException(nameof(levelIndex));
            return $"Puzzles/puzzle_{levelIndex + 1:D2}";
        }

        public static bool IsColored(GameSaveData save, int levelIndex, int mode)
        {
            return save != null && save.modes != null && mode >= 0 && mode < save.modes.Length
                && save.modes[mode]?.levels != null && levelIndex >= 0
                && levelIndex < save.modes[mode].levels.Length
                && save.modes[mode].levels[levelIndex] != null
                && save.modes[mode].levels[levelIndex].stars > 0;
        }

        public static int CompletedModes(GameSaveData save, int levelIndex)
        {
            int count = 0;
            for (int mode = 0; mode < 4; mode++) if (IsColored(save, levelIndex, mode)) count++;
            return count;
        }
    }
}
