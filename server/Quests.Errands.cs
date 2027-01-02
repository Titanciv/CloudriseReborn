namespace CloudriseReborn;

/// <summary>
/// Quests that want more than one talk: several of something, a thing from the bag to use, an exact place. All of that is only known with the tables of the original (Content.Errands.cs writes it into the quests). Without
/// them every goal is done once and every place has the same size, as before.
/// </summary>
static partial class Quests
{
    const int RegionRadius = 1000; // the borders of the areas are not in the client
    const int Beside = 300;        // with known borders: close to the middle is enough, somebody running only tells where he is every few metres

    public static bool IsAt(Goal g, Place at) => g.Area?.Holds(at.X, at.Y, at.Z) == true
        || g.Place is { } p && Math.Pow(p[0] - at.X, 2) + Math.Pow(p[1] - at.Y, 2) + Math.Pow(p[2] - at.Z, 2) is var far && far < Math.Pow(g.Area is null ? RegionRadius : Beside, 2);

    /// <summary>The further ones of a thing have numbers from here on.</summary>
    const long FirstFurther = 9_000_000, LastFurther = 9_099_999; // between what is hidden and the things of the General page
    static bool IsFurther(long uid) => uid is > FirstFurther and <= LastFurther;
    const int MostOfOne = 12, NextPlace = 150, Room = 110;

    /// <summary>
    /// Of a thing a quest wants several of, all stand there that the original had, and nobody has to find or defeat more than there are. What the original called only for that quest (Apart) comes last.
    /// </summary>
    static void Multiply()
    {
        bool counts = Config.Now.Quests.Counts;
        long uid = FirstFurther;
        foreach (var here in counts ? All.Values.SelectMany(q => q.Goals).Where(g => g.Count > 1 && !g.Hunt && g.Item == 0).GroupBy(g => g.Map).ToArray() : [])
            foreach (int tid in here.SelectMany(g => g.Tids).Distinct())
            {
                if (On(here.Key).FirstOrDefault(n => n.Tid == tid) is not { Uid: < Crafting.FirstUid } first) continue;
                double Off(float[] at, float x, float y) => Math.Sqrt(Math.Pow(at[0] - x, 2) + Math.Pow(at[1] - y, 2));
                var more = new List<float[]>();
                foreach (var f in (Origin.Of(here.Key)?.Folk ?? []).Where(f => f.Tid == tid).OrderBy(f => f.Apart))
                    if (Off(f.At, first.X, first.Y) > NextPlace && !more.Exists(o => Off(f.At, o[0], o[1]) < NextPlace) && more.Count < MostOfOne - 1) more.Add(f.At);
                foreach (var at in more)
                {
                    var one = first with { Uid = ++uid, X = at[0], Y = at[1], Z = at[2], Face = at[3], From = Origin.Here };
                    // Somebody of ours can stand there, a step aside is enough
                    for (int i = 1; i <= 16 && On(here.Key).Any(o => Off([o.X, o.Y], one.X, one.Y) < Room && Math.Abs(o.Z - one.Z) < 200); i++)
                        one = one with { X = at[0] + (float)(Room * (1 + i / 8) * Math.Cos(i * Math.PI / 4)), Y = at[1] + (float)(Room * (1 + i / 8) * Math.Sin(i * Math.PI / 4)) };
                    Npcs[here.Key] = [.. On(here.Key), one];
                }
            }
        foreach (var (id, q) in All.ToArray())
            if (q.Goals.Any(g => g.Count > 1)) All[id] = q with { Goals = [.. q.Goals.Select(g => g.Count == 1 ? g : g with { Times = counts ? Math.Min(g.Times, g.Item != 0 ? g.Times : Standing(g)) : 0 })] };
    }

    /// <summary>How many there are of what a goal is after. In a dungeon somebody else puts up the enemies.</summary>
    static int Standing(Goal g) => Dungeons.All.ContainsKey(g.Map) && g.Hunt ? Origin.Of(g.Map)?.Crew.Count(f => g.Tids.Contains(f.Tid)) ?? 0
        : (g.Hunt ? Enemies.GetValueOrDefault(g.Map, []) : On(g.Map)).Count(n => g.Tids.Contains(n.Tid));

    /// <summary>A thing somebody can work on for a quest of his right now, and the goal that wants it.</summary>
    public static (Npc Npc, Goal Goal)? ToWorkOn(State s, int map, long uid)
    {
        if (On(map).FirstOrDefault(n => n.Uid == uid) is not { } npc) return null;
        foreach (var (id, status) in s.Active)
            if (status == Accepted)
                foreach (var (i, g) in All[id].Goals.Index())
                    if (g.Kind == "TargetGear" && g.Map == map && g.Tids.Contains(npc.Tid) && !s.Has(id, i)) return (npc, g);
        return null;
    }

    /// <summary>The goals that want a thing from the bag to be used.</summary>
    public static IEnumerable<(int Id, int Index, Goal Goal)> UsesOf(State s, int tid) => s.Active.Where(a => a.Value == Accepted)
        .SelectMany(a => All[a.Key].Goals.Index().Where(g => g.Item.Item == tid && !s.Has(a.Key, g.Index)).Select(g => (a.Key, g.Index, g.Item)));

    /// <summary>It was used, at the right place.</summary>
    public static Task Used(Connection c, State s, int id, int index, CancellationToken stop) => s.Active.GetValueOrDefault(id) == Accepted && !s.Has(id, index) ? Reached(c, s, id, index, stop) : Task.CompletedTask;

    static readonly Lazy<HashSet<int>> Lent = new(() => [.. All.Values.SelectMany(q => (q.Gives ?? []).Select(g => g[0]).Concat(q.Goals.Select(g => g.Item))).Where(t => t != 0)]);
    public static bool IsLent(int tid) => Lent.Value.Contains(tid);

    /// <summary>What the quests of a player lend him right now. A thing that is used up is there as often as it is still needed.</summary>
    public static Dictionary<int, int> LentTo(State s)
    {
        var all = new Dictionary<int, int>();
        void Need(int tid, int n) => all[tid] = Math.Max(all.GetValueOrDefault(tid), n);
        foreach (int id in s.Active.Keys)
        {
            var q = All[id];
            foreach (var g in q.Gives ?? []) if (q.Goals.All(u => u.Item != g[0])) Need(g[0], g[1]);
            foreach (var (i, g) in q.Goals.Index())
                if (g.Item != 0 && (Origin.ToolOf(g.Item)?.Spent ?? 0) is var spent && (spent == 0 || !s.Has(id, i))) Need(g.Item, spent == 0 ? 1 : spent * (g.Count - s.Some.GetValueOrDefault((id, i))));
        }
        return all;
    }

    /// <summary>A bag has what the quests lend, and nothing of those that are over. True if something has changed.</summary>
    public static bool Lend(State s, Bag bag)
    {
        if (Lent.Value.Count == 0) return false;
        var wanted = LentTo(s);
        bool changed = false;
        foreach (int tid in wanted.Keys.Concat(bag.LentOut.Where(IsLent)).Distinct().ToArray())
        {
            int want = wanted.GetValueOrDefault(tid), has = bag.Count(tid);
            if (has == want || want > 0 && has > want || want > has && bag.Awaits(tid)) continue;
            if (want > has) bag.Give(tid, want - has); else bag.Remove(tid, has);
            changed = true;
        }
        return changed;
    }

    /// <summary>Whether the next thing to do for a quest is to use something that leads nowhere: a letter can be read anywhere.</summary>
    public static bool Lends(State s, int id) => s.Active.GetValueOrDefault(id) == Accepted && All[id].Goals.Index().FirstOrDefault(g => !s.Has(id, g.Index)).Item is { Item: not 0 };

    /// <summary>How much is done of a quest, every single thing counted.</summary>
    public static int Steps(State s, int id) => All[id].Goals.Index().Sum(g => s.Active.ContainsKey(id) && s.Has(id, g.Index) ? g.Item.Count : s.Some.GetValueOrDefault((id, g.Index)));
}
