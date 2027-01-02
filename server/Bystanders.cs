using System.Text.Json;

namespace CloudriseReborn;

/// <summary>
/// Whoever only belongs to the life of a place: citizens, guards, children, animals, carts. The client does not know where they stood, so without the tables of the original the towns are empty except for the people of the quests.
/// A player has those around him, see Game.Bystanders.cs. They have no part in quests, shops or fights, but most of them say their line.
/// </summary>
static class Bystanders
{
    /// <summary>Their numbers, one after another over all maps.</summary>
    public const int First = 12_000_000;
    /// <summary>So far one saw others in the original (default_syncrange_radius, 80 m), and the islands in the sky from further away.</summary>
    const double Usual = 8000, High = 20_000;
    const int Skies = 2534;
    public static double SightOn(int map) => map == Skies ? High : Usual;

    const double SameSpot = 60; // closer to one of our people than this he would stand inside of him
    const int Crowd = 3; // so many with the same number and nobody is a single person

    const double Cell = 4000;
    sealed record Town(Quests.Npc[] All, Dictionary<(int, int), Quests.Npc[]> Cells) { public readonly Quests.Npc[] Walking = [.. All.Where(n => n.Stroll is { Way: > 0 })]; }
    static readonly Lazy<Dictionary<int, Town>> Maps = new(Read);
    /// <summary>Others for a part of the self-test.</summary>
    static readonly Setting<Dictionary<int, Town>?> Own = new(null);
    internal static void ForTest(IReadOnlyDictionary<int, Quests.Npc[]>? people) => Own.Now = people?.ToDictionary(m => m.Key, m => Sorted(m.Value));

    static Town? At(int map) => Config.Now.Bystanders ? (Own.Now ?? Maps.Value).GetValueOrDefault(map) : null;
    public static Quests.Npc[] On(int map) => At(map)?.All ?? [];
    /// <summary>Way: a way of his map, 0 for none. Band: his group on it. Aside: how far ahead and to the left of it. Wander: how far he goes from his place without a way.</summary>
    public sealed record Stroll(int Way, int Band, int[]? Aside, int Wander);

    /// <summary>The portals come and go with them, see <see cref="Origin.Gate"/>.</summary>
    public const int FirstGate = First + 900_000;
    public static bool IsOne(long uid) => uid is >= First and < First + 1_000_000;

    static (int, int) CellOf(double x, double y) => ((int)Math.Floor(x / Cell), (int)Math.Floor(y / Cell));
    static Town Sorted(Quests.Npc[] people) => new(people, people.Where(n => n.Stroll is not { Way: > 0 }).GroupBy(n => CellOf(n.X, n.Y)).ToDictionary(g => g.Key, g => g.ToArray()));

    /// <summary>Those on a way, who can be anywhere along it.</summary>
    public static IEnumerable<Quests.Npc> Walking(int map) => At(map)?.Walking.Where(IsThere) ?? [];

    static readonly System.Collections.Concurrent.ConcurrentDictionary<string, (long At, bool On)> Seasons = [];
    /// <summary>Whoever comes for a festival is only there while it lasts. It is enough to look at the calendar now and then.</summary>
    static bool IsThere(Quests.Npc n)
    {
        if (n.Season is not [var since, var until]) return true;
        long now = Environment.TickCount64;
        if (Seasons.TryGetValue(since + until, out var known) && now - known.At < 60_000) return known.On;
        return (Seasons[since + until] = (now, Festivals.IsBetween(since, until, DateTime.Now))).On;
    }

    /// <summary>Everybody so far around a place, the closest first. Not those on a way.</summary>
    public static IEnumerable<Quests.Npc> Near(Place at, double reach)
    {
        if (at.Copy is not null || At(at.Map) is not { } map) return [];
        var ((left, low), (right, high)) = (CellOf(at.X - reach, at.Y - reach), CellOf(at.X + reach, at.Y + reach));
        return from x in Enumerable.Range(left, right - left + 1) from y in Enumerable.Range(low, high - low + 1) from n in map.Cells.GetValueOrDefault((x, y), []) where IsThere(n)
               let way = Math.Pow(n.X - at.X, 2) + Math.Pow(n.Y - at.Y, 2) where way < reach * reach orderby way select n;
    }

    static Dictionary<int, Town> Read()
    {
        var all = new Dictionary<int, Town>();
        int number = First;
        var faces = Faces(Origin.Maps.Values.SelectMany(p => p.Folk).Where(f => f.Everyday).Select(f => f.Tid).Distinct().Select(Origin.LookOf).OfType<Dictionary<string, JsonElement>>());
        foreach (var (map, plan) in Origin.Maps) // all of them count, so a number stays with its figure whatever is left out
        {
            Quests.Npc[] people = [.. Pick(plan.Folk, Quests.On(map), Origin.LookOf, faces, number), .. Origin.GatesOn(map).Index().Where(g => Origin.LookOf(g.Item.Tid) is not null).Select(g => GateOf(g.Item, FirstGate + map * 20 + g.Index))];
            if (people.Length > 0) all[map] = Sorted(people);
            number += plan.Folk.Length;
        }
        Program.Log($"{all.Values.Sum(m => m.All.Length)} everyday people on {all.Count} maps");
        return all;
    }

    static Quests.Npc GateOf(Origin.Gate g, int uid) => new(g.Tid, uid, g.At[0], g.At[1], g.At[2], g.At[3], Origin.LookOf(g.Tid)!) { Bystander = true, Leads = new(g.Map, g.Arrive[0], g.Arrive[1], g.Arrive[2], g.Arrive[3]) };

    static string Word(Dictionary<string, JsonElement> look, string field) => look.TryGetValue(field, out var n) && n.ValueKind == JsonValueKind.String ? n.GetString()! : "";
    static string NameOf(Dictionary<string, JsonElement> look) => Word(look, "prop_base_name");

    /// <summary>The bodies only one name has: those of a single person.</summary>
    internal static HashSet<string> Faces(IEnumerable<Dictionary<string, JsonElement>> looks) => [.. looks.Where(l => NameOf(l) != "").Select(l => (Body: Word(l, "prop_base_model_id"), Name: NameOf(l))).Distinct().CountBy(l => l.Body).Where(b => b.Value == 1).Select(b => b.Key)];

    /// <summary>
    /// Who of these stands there beside our own people. The original had somebody of the story once for every part of it, each with a number of his own, and a script showed the right one. So whoever we have as well is left to us,
    /// and of any other person with several numbers only the first one comes.
    /// </summary>
    internal static Quests.Npc[] Pick(Origin.Someone[] folk, Quests.Npc[] ours, Func<int, Dictionary<string, JsonElement>?> lookOf, HashSet<string> faces, int first)
    {
        var all = folk.Index().Where(f => f.Item.Everyday && lookOf(f.Item.Tid) is not null).Select(f => (f.Index, Who: f.Item, Look: lookOf(f.Item.Tid)!)).ToArray();
        var known = ours.Select(n => NameOf(n.Template)).Where(n => n != "").ToHashSet();
        List<(int Index, Origin.Someone Who, Dictionary<string, JsonElement> Look)> here = [];
        foreach (var name in all.GroupBy(f => NameOf(f.Look)))
        {
            var some = name.Where(f => !f.Who.Plain).ToArray();
            int kinds = some.Select(f => f.Who.Tid).Distinct().Count();
            bool met = name.Key != "" && known.Contains(name.Key), person = name.Key != "" && some.Length < Crowd * kinds && (met || kinds > 1 && some.All(f => faces.Contains(Word(f.Look, "prop_base_model_id"))));
            here.AddRange(name.Where(f => f.Who.Plain).Concat(!person ? some : met ? [] : some.Take(1)));
        }
        static double Way(Quests.Npc n, float[] at) => Math.Pow(n.X - at[0], 2) + Math.Pow(n.Y - at[1], 2);
        // Of every number we have one is ours: the closest
        var his = ours.Select(n => here.Where(f => f.Who.Tid == n.Tid).OrderBy(f => Way(n, f.Who.At)).Select(f => (int?)f.Index).FirstOrDefault()).ToHashSet();
        return [.. from f in here.OrderBy(f => f.Index) let at = f.Who.At
            where !his.Contains(f.Index) && !ours.Any(n => Math.Abs(n.Z - at[2]) < 500 && Way(n, at) < SameSpot * SameSpot)
            select new Quests.Npc(f.Who.Tid, first + f.Index, at[0], at[1], at[2], at[3], f.Look) { Stretch = f.Who.Size, Pose = f.Who.Pose, Idle = f.Who.Idle ?? "", Habit = f.Who.Habit ?? "", Bystander = true, Season = f.Who.Time, Stroll = f.Who.Way == 0 && f.Who.Wander == 0 ? null : new(f.Who.Way, f.Who.Band, f.Who.Aside, f.Who.Wander) }];
    }
}
