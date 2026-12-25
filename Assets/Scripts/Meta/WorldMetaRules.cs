using System;
using System.Collections.Generic;

namespace Slidoo
{
    // Engine-free rules. Level IDs retain the existing mode*30+index identity.
    public static class WorldMetaRules
    {
        public const int IslandCount = 6, LevelCount = 120;
        public static readonly int[] Milestones = { 1, 3, 6, 10, 15, 20 };
        public static readonly string[] Names = { "Quiet Lake", "Little Village", "Orchard Valley", "Windmill Hills", "Lantern Woods", "Festival Island" };
        public static readonly string[] Assets = { "quiet", "village", "orchard", "windmill", "lantern", "festival" };
        public static readonly string[][] Projects = {
            new[] { "Restore cottage", "Connect the lake", "Plant the garden", "Connect the bridge", "Grow the orchard", "Place final garden" },
            new[] { "Restore houses", "Connect the market", "Plant village flowers", "Connect the square", "Open the bakery", "Place village garden" },
            new[] { "Plant fruit trees", "Connect irrigation", "Grow flower beds", "Connect the harvest route", "Prepare the harvest", "Place harvest garden" },
            new[] { "Restore the mill", "Connect the wind route", "Plant the fields", "Connect the mill path", "Open the lookout", "Place hill garden" },
            new[] { "Restore forest cabin", "Connect the lanterns", "Plant forest flowers", "Connect the forest path", "Light the grove", "Place lantern garden" },
            new[] { "Restore the market", "Connect the plaza", "Decorate the stage", "Connect the harbour", "Light the festival", "Place celebration garden" }
        };
        public static int Count(GameSaveData save) => save.worldMeta.completedLevelIds.Length;
        public static int Threshold(int island, int project) => island * 20 + Milestones[project];
        public static bool IsConnection(int project) => project == 1 || project == 3;
        public static bool Available(GameSaveData save, int island) => island >= 0 && island < 6 && (island == 0 || Count(save) >= island * 20 + 1);
        public static int Pending(GameSaveData save)
        {
            int n = 0;
            for (int i = 0; i < 6; i++) for (int p = save.worldMeta.islands[i].completedProjects; p < 6; p++)
                if (Count(save) >= Threshold(i, p)) n++;
            return n;
        }
        public static void Normalize(GameSaveData save)
        {
            if (save.worldMeta == null) save.worldMeta = new WorldMetaSave();
            var meta = save.worldMeta;
            var ids = new List<int>();
            for (int m = 0; m < Math.Min(4, save.modes?.Length ?? 0); m++)
                for (int l = 0; l < Math.Min(30, save.modes[m]?.levels?.Length ?? 0); l++)
                    if (save.modes[m].levels[l] != null && save.modes[m].levels[l].stars > 0) ids.Add(m * 30 + l);
            meta.completedLevelIds = ids.ToArray();
            if (meta.islands == null) meta.islands = new WorldIslandSave[6];
            if (meta.islands.Length != 6) Array.Resize(ref meta.islands, 6);
            meta.lastIsland = Math.Max(0, Math.Min(5, meta.lastIsland));
            for (int i = 0; i < 6; i++)
            {
                var s = meta.islands[i] ?? (meta.islands[i] = new WorldIslandSave());
                int eligible = 0;
                while (eligible < 6 && ids.Count >= Threshold(i, eligible)) eligible++;
                s.completedProjects = Math.Max(0, Math.Min(eligible, s.completedProjects));
                if (s.completedProjects == 6)
                {
                    s.taskActive = false;
                    if (!Valid(s.layout, true)) { s.layout = Solved(); s.layout[1] = 8; }
                }
                else
                {
                    if (!Valid(s.layout, false)) s.layout = Start(i, s.completedProjects);
                    if (s.completedProjects >= eligible || !IsConnection(s.completedProjects)) s.taskActive = false;
                }
                AssembleDiorama(s);
                if (!Valid(s.undoLayout, false)) s.undoLayout = null;
                s.moves = Math.Max(0, s.moves);
            }
        }
        // Each illustrated board reserves the bottom-right tile for the garden.
        static void AssembleDiorama(WorldIslandSave s)
        {
            if (s.completedProjects < 5) return;
            for (int tile = 0; tile < 8; tile++) s.layout[tile] = tile;
            s.layout[8] = s.completedProjects == 6 ? 8 : -1;
            s.undoLayout = null;
        }
        public static int[] Solved() => new[] { 0, -1, 2, 3, 4, 5, 6, 7, 1 };
        public static int[] Start(int island, int project)
        {
            var a = Solved();
            int[] route = { 4, 7, 8, 5, 4, 1, 0, 3 };
            int depth = project == 1 && island == 0 ? 1 : Math.Min(8, 3 + island + (project == 3 ? 1 : 0));
            int z = 1;
            for (int n = 0; n < depth; n++) { int i = route[n]; a[z] = a[i]; a[i] = -1; z = i; }
            return a;
        }
        public static bool Valid(int[] a, bool filled)
        {
            if (a == null || a.Length != 9) return false;
            var set = new HashSet<int>(a);
            if (set.Count != 9) return false;
            for (int i = 0; i < 8; i++) if (!set.Contains(i)) return false;
            return set.Contains(filled ? 8 : -1);
        }
        public static bool Adjacent(int a, int b) => a >= 0 && b >= 0 && Math.Abs(a % 3 - b % 3) + Math.Abs(a / 3 - b / 3) == 1;
        // Three authored port types: source east, channel west/east, destination west.
        // The route theme changes by island but the ports retain this contract.
        public static bool Connected(int[] a)
        {
            if (!Valid(a, false)) return false;
            int source = Array.IndexOf(a, 3);
            return source % 3 == 0 && a[source + 1] == 4 && a[source + 2] == 5;
        }
        public static bool Claim(GameSaveData save, int island)
        {
            if (!Available(save, island)) return false;
            var s = save.worldMeta.islands[island]; int p = s.completedProjects;
            if (p >= 6 || s.taskActive || Count(save) < Threshold(island, p)) return false;
            if (IsConnection(p)) { s.taskActive = true; s.layout = Start(island, p); s.moves = 0; s.undoLayout = null; }
            else if (p == 5) { int z = Array.IndexOf(s.layout, -1); if (z < 0) return false; s.layout[z] = 8; s.completedProjects++; s.undoLayout = null; }
            else s.completedProjects++;
            AssembleDiorama(s);
            return true;
        }
        public static bool Move(GameSaveData save, int island, int tile)
        {
            if (!Available(save, island) || tile < 0 || tile > 7) return false;
            var s = save.worldMeta.islands[island];
            if (!s.taskActive || !Valid(s.layout, false)) return false;
            int i = Array.IndexOf(s.layout, tile), z = Array.IndexOf(s.layout, -1);
            if (!Adjacent(i, z)) return false;
            s.undoLayout = (int[])s.layout.Clone(); s.layout[z] = tile; s.layout[i] = -1; s.moves++;
            if (Connected(s.layout)) { s.taskActive = false; s.completedProjects++; s.undoLayout = null; }
            return true;
        }
        public static bool ResetTask(GameSaveData save, int island, bool undo)
        {
            var s = save.worldMeta.islands[island];
            if (!s.taskActive) return false;
            if (undo) { if (s.undoLayout == null) return false; s.layout = s.undoLayout; s.undoLayout = null; s.moves = Math.Max(0, s.moves - 1); }
            else { s.layout = Start(island, s.completedProjects); s.undoLayout = null; s.moves = 0; }
            return true;
        }
        public static int Hint(int[] layout)
        {
            if (!Valid(layout, false) || Connected(layout)) return -1;
            var queue = new Queue<Tuple<int[], int>>(); var visited = new HashSet<string>();
            queue.Enqueue(Tuple.Create((int[])layout.Clone(), -1)); visited.Add(Key(layout));
            while (queue.Count > 0 && visited.Count <= 60000)
            {
                var node = queue.Dequeue(); var a = node.Item1;
                if (Connected(a)) return node.Item2;
                int z = Array.IndexOf(a, -1);
                for (int i = 0; i < 9; i++) if (Adjacent(i, z))
                {
                    var b = (int[])a.Clone(); b[z] = b[i]; b[i] = -1;
                    if (visited.Add(Key(b))) queue.Enqueue(Tuple.Create(b, node.Item2 < 0 ? a[i] : node.Item2));
                }
            }
            return -1;
        }
        static string Key(int[] a) { var c = new char[9]; for (int i = 0; i < 9; i++) c[i] = (char)('A' + a[i] + 1); return new string(c); }
    }
}
