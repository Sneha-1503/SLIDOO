using System;

namespace Slidoo
{
    [Serializable]
    public struct RankedRun
    {
        public int lp, stars, moves;
        public long millis;

        public RankedRun(int points, int rating, int count, float seconds)
        {
            lp = points;
            stars = rating;
            moves = Math.Max(0, count);
            millis = (long)Math.Round(Math.Max(0, seconds) * 1000d);
        }

        public void Include(RankedRun run)
        {
            // Stars are the best rating for this puzzle, independent of the LP run.
            stars = Math.Max(stars, run.stars);
            if (run.lp < lp || (run.lp == lp &&
                (run.moves > moves || (run.moves == moves && run.millis >= millis)))) return;
            lp = run.lp;
            moves = run.moves;
            millis = run.millis;
        }

        public long[] Values() => new long[] { lp, stars, moves, millis };
    }

    [Serializable]
    public sealed class LeaderboardPoints
    {
        // 120 regular levels, 12 single challenges and one full marathon.
        private const int Slots = 133;
        private static readonly int[] Base = { 10, 20, 30, 50 };
        private static readonly int[] Special = { 20,40,60,100, 20,40,60,100, 25,50,75,120, 200 };
        public RankedRun[] lifetime;
        public RankedRun[] weekly;
        public string week;

        private static LeaderboardPoints Get(GameSaveData save, bool persist = true)
        {
            var book = save.leaderboard ?? new LeaderboardPoints();
            if (persist) save.leaderboard = book;
            else if (book.lifetime == null || book.lifetime.Length != Slots)
                book = new LeaderboardPoints { weekly = book.weekly, week = book.week };
            if (book.lifetime == null || book.lifetime.Length != Slots)
            {
                Array.Resize(ref book.lifetime, Slots);
                for (int i = 0; i < 120; i++)
                {
                    var level = save.modes?[i / 30]?.levels?[i % 30];
                    if (level == null || level.stars <= 0) continue;
                    book.lifetime[i].Include(new RankedRun(Base[i / 30] * level.stars,
                        level.stars, level.bestMoves, level.bestTime));
                }
                var c = save.challenges;
                for (int i = 0; i < Special.Length; i++)
                    if (c?.firstWins != null && i < c.firstWins.Length && c.firstWins[i])
                        book.lifetime[120+i].Include(new RankedRun(Special[i], 0, c.bestMoves[i], c.bestTimes[i]));
            }
            return book;
        }

        public static long MondayMillis(string week)
        {
            if (string.IsNullOrEmpty(week)) return 0;
            return DateTimeOffset.ParseExact(week, "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture,
                System.Globalization.DateTimeStyles.AssumeUniversal).ToUnixTimeMilliseconds();
        }

        public static int TargetSeconds(int moveTarget) => Math.Max(15, 2 * moveTarget);

        public static void Level(GameSaveData save, int mode, int index, int stars, int moves,
            float seconds, int moveTarget, bool usedPowerup, string verifiedWeek)
        {
            bool efficient = moves <= moveTarget;
            bool quick = seconds <= TargetSeconds(moveTarget);
            int points = Base[mode] * stars + (efficient ? 15 : 0) + (quick ? 10 : 0)
                + (usedPowerup ? 0 : 10) + (efficient && quick && !usedPowerup ? 15 : 0);
            Get(save).Record(mode * 30 + index, new RankedRun(points, stars, moves, seconds), verifiedWeek);
        }

        public static void Challenge(GameSaveData save, int key, int moves, float seconds, string verifiedWeek)
        {
            Get(save).Record(120 + key, new RankedRun(Special[key], 0, moves, seconds), verifiedWeek);
        }

        private void Record(int slot, RankedRun run, string verifiedWeek)
        {
            lifetime[slot].Include(run);
            if (string.IsNullOrEmpty(verifiedWeek)) return;
            if (week != verifiedWeek || weekly == null || weekly.Length != Slots)
            {
                weekly = new RankedRun[Slots];
                week = verifiedWeek;
            }
            weekly[slot].Include(run);
        }

        public static RankedRun Total(GameSaveData save, string verifiedWeek = null)
        {
            var book = Get(save, false);
            var records = verifiedWeek == null ? book.lifetime :
                (!string.IsNullOrEmpty(verifiedWeek) && verifiedWeek == book.week ? book.weekly : null);
            RankedRun total = default;
            if (records != null)
                foreach (var item in records)
                {
                    total.lp += item.lp;
                    total.stars += item.stars;
                    total.moves += item.moves;
                    total.millis += item.millis;
                }
            return total;
        }
    }
}
