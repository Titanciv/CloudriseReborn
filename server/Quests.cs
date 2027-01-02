using System.Text.Json;

namespace CloudriseReborn;

/// <summary>
/// The first quests of the prologue and all quests that need talking, using objects or reaching a place. Texts, NPC templates, the quest order
/// and the places of the NPCs come from the client's own tables (see <see cref="Content"/>).
/// </summary>
static partial class Quests
{
    /// <summary>Main: the client counts it to the main story.</summary>
    public sealed record Quest(string Name, string Description, string Hint, int AcceptNpc, int SubmitNpc,
        int Map, int SubmitMap, int Vocations, int[] Pre, bool AnyPre, int[] Mutex, Goal[] Goals, string? Accept, string? Submit, int Level = 0, bool Main = false, Acts? Acts = null)
    {
        /// <summary>The things for the bag somebody gets on accepting it, each with its number. They are gone with the quest. Null: none, or nobody knows. See Quests.Errands.cs.</summary>
        public int[][]? Gives { get; init; }
    }

    /// <summary>What is said without a window: after the quest was accepted, after all is done for it, after it was handed in. Null where nobody says anything.</summary>
    public sealed record Acts(string? Accepted, string? Finished, string? Submitted);

    /// <summary>Something to do for a quest. Kind is the client's name for it, Tids are the NPCs or objects, any of them will do. A region has only a place.
    /// TargetCustom had a script on the original server: here it is done by talking to the NPC, by reaching the place or by defeating a figure the client has among the hostile ones. Step is its number.</summary>
    public sealed record Goal(string Kind, int[] Tids, int Map, float[]? Place = null, int Step = 0)
    {
        /// <summary>Done by defeating somebody. The phantom of the mausoleum (5637) is an elite enemy without any words, but the client calls its goal a scripted one.</summary>
        [System.Text.Json.Serialization.JsonIgnore] public bool Hunt => Kind == "TargetMonster" || Kind == "TargetCustom" && Map == 5 && Tids is [5637];
        /// <summary>The line of the original for it. Null: nobody knows, then the hint of the quest stands there.</summary>
        public string? Text { get; init; }
        /// <summary>How many of it, if the original wants more than one and has them.</summary>
        public int Times { get; init; }
        [System.Text.Json.Serialization.JsonIgnore] public int Count => Math.Max(1, Times);
        /// <summary>The thing from the bag that has to be used. Tids is who has to be near then.</summary>
        public int Item { get; init; }
        /// <summary>The borders of the place. Without them it counts as reached from a few metres away.</summary>
        public Origin.Place? Area { get; init; }
        /// <summary>A place to walk to, and nothing else.</summary>
        [System.Text.Json.Serialization.JsonIgnore] public bool Walk => Tids.Length == 0 && Item == 0;
    }

    public sealed record Npc(int Tid, long Uid, float X, float Y, float Z, float Face, Dictionary<string, JsonElement> Template, int Level = Levels.First, string From = "")
    {
        /// <summary>A boss has Size times the health and hits Power times as hard as others of its level. Mode is the difficulty of the dungeon, 0 in the open world.</summary>
        public bool Boss { get; init; }
        public double Size { get; init; } = 1;
        public double Power { get; init; } = 1;
        /// <summary>In a dungeon: how much health somebody with the equipment it is made for has, and for how many players it is made. From that comes how hard it hits, see Fight.Blows.cs. 0 elsewhere, there its level counts.</summary>
        public double Foe { get; init; }
        /// <summary>How long the original planned the fight with this boss, and how hard he hits a large group. Null: everybody is the same, see <see cref="Measures"/>.</summary>
        public Measures.Fit? Planned { get; init; }
        /// <summary>The level of equipment it is made for, the number beside the sword on the plate over it, and into how many bars the client divides its health. 0: it shows 1, and one bar.</summary>
        public int MadeFor { get; init; }
        public int Bars { get; init; }
        public int Party { get; init; } = 1;
        /// <summary>How many times the health of its level those of this dungeon have, for whoever a boss calls.</summary>
        public double Tier { get; init; } = 1;
        public int Mode { get; init; }
        /// <summary>The difficulty whose fight it has, if the client does not list its own, see <see cref="Dungeons.Mode.Like"/>.</summary>
        public int Like { get; init; }
        public int Fights => Like != 0 ? Like : Mode;
        /// <summary>What the client calls it: 0 ordinary, 1 elite, 2 boss. Kind is its rank for the loot lists, from 1 for ordinary ones, 0 has none.</summary>
        public int Rank { get; init; }
        public int Kind { get; init; }
        /// <summary>The body of a boss who cannot be seen himself, see <see cref="Dungeons.Boss.Shown"/>.</summary>
        public Npc? Shown { get; init; }
        /// <summary>The patrol it belongs to, see Fight.Patrols.cs.</summary>
        public Dungeons.Patrol? Walks { get; init; }
        /// <summary>How far it strolls around its place where the original says so, 0 for one that stands still. Null: like all others of its kind.</summary>
        public int? Roams { get; init; }
        /// <summary>An enemy that stands among people. It leaves players alone until they attack it.</summary>
        public bool Meek { get; init; }
        /// <summary>How it stands there: a row of monster_action, 0 for its own. Idle, Habit: single movements instead, empty for its own.</summary>
        public int Pose { get; init; }
        public string Idle { get; init; } = "";
        public string Habit { get; init; } = "";
        /// <summary>One of the everyday people, see <see cref="Bystanders"/>, and where he walks, see <see cref="Strolls"/>.</summary>
        public bool Bystander { get; init; }
        public Bystanders.Stroll? Stroll { get; init; }
        /// <summary>He only comes for a festival: from when until when, see <see cref="Festivals.IsBetween"/>.</summary>
        public string[]? Season { get; init; }
        /// <summary>Where a portal leads.</summary>
        public Place? Leads { get; init; }
        /// <summary>Something its row of the client says, which is yes unless there is a 0.</summary>
        public bool Is(string field) => !Template.TryGetValue(field, out var value) || value.ValueKind switch { JsonValueKind.False => false, JsonValueKind.Number => value.GetDouble() != 0, _ => true };
        /// <summary>
        /// The same person stands there in peace as well, and a single step of a quest wants to fight it: the master of a class who tests somebody, or a quarrel. The script of the
        /// quest called this one, so it is only there while somebody needs it, see Game.Rivals.cs.
        /// </summary>
        public bool Rival { get; init; }
        /// <summary>To practise on: it stands there, does nothing and never falls, see Fight.Practice.cs.</summary>
        public bool Dummy { get; init; }
        /// <summary>One the lantern shows, see <see cref="Spirits"/>. The map of the client marks it.</summary>
        public bool Spirit { get; init; }
        /// <summary>Of an event in the open world, see <see cref="HeroicEvents"/>. Once defeated it does not come back.</summary>
        public bool Event { get; init; }
        /// <summary>Somebody takes it along: ores, herbs, hidden things. A right click does it too.</summary>
        public bool Loose { get; init; }
        /// <summary>A text the client's scripts read, such as what the compass points at.</summary>
        public string Mark { get; init; } = "";
        /// <summary>How long it stays away after a defeat, 0 for the usual time.</summary>
        public int ReturnMinutes { get; init; }
        public string Text(string key) => Template.TryGetValue(key, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString()! : "";
        /// <summary>Its name without the notation of the client.</summary>
        public string Called => Text("prop_base_name") is var n && n.StartsWith("L(\"", StringComparison.Ordinal) && n.EndsWith("\")", StringComparison.Ordinal) ? n[3..^2] : n;
        /// <summary>
        /// How much larger than its model it is, the same for everybody who sees it: what somebody has set by hand, what the original says about this one or about its kind, what players remember, or what the export says.
        /// The original took any number between two.
        /// </summary>
        public double Scale => Sizes.Own(Tid) ?? Between(Stretch ?? Origin.SizeOf(Tid)) ?? Sizes.Of(Tid) ?? OfTables;
        public double[]? Stretch { get; init; }
        double? Between(double[]? size) => size is [> 0 and var low, > 0 and var high] ? Math.Round(low + (high - low) * (Uid * 0.6180339887 % 1), 3) : null;
        double OfTables => Template.TryGetValue("scale", out var v) && v.ValueKind == JsonValueKind.Array && v.GetArrayLength() == 2 && v[0].GetDouble() is var low && v[1].GetDouble() is var high
            ? Math.Round(low + (high - low) * (Uid * 0.6180339887 % 1), 3) : 1;
        /// <summary>Half the width (0) and the height (1) of its body, from the box the client has for it and how large it is drawn. Null if there is none.</summary>
        public double? BodyOf(int which) => Template.TryGetValue("body", out var v) && v.ValueKind == JsonValueKind.Array && v.GetArrayLength() > which && v[which].GetDouble() is > 0 and var size ? size * Scale : null;
        public int Int(string key) => Template.TryGetValue(key, out var v) && v.ValueKind == JsonValueKind.Number ? v.GetInt32() : 0;
    }

    sealed record File(Dictionary<int, Quest> Quests, Dictionary<int, Dictionary<int, NpcEntry>> Npcs, Dictionary<int, Dictionary<int, NpcEntry>> Enemies);
    sealed record NpcEntry(float[] Place, Dictionary<string, JsonElement> Template, int Level = Levels.First, string From = "", int Rank = 0, int Kind = 0);

    // Status values of the client: 0 unknown, 1 not acceptable, 2 acceptable, 3 accepted, 4 ready to submit, 5 submitted
    public const int Accepted = 3, Ready = 4;
    const int GivenUp = 372, Link = 547, Whereabouts = 307;

    const int FinishWords = 8434 / 64 + 1; // highest quest id in the client

    public static readonly Dictionary<int, Quest> All;
    static readonly Dictionary<int, Npc[]> Npcs;
    public static readonly Dictionary<int, Npc[]> Enemies; // by map, for the quests that ask to defeat them
    public static Npc[] On(int map) => Npcs.GetValueOrDefault(map, []);

    /// <summary>The height of the lowest person, enemy or quest place of a map, the largest number if none is known.</summary>
    public static double LowestOn(int map) => On(map).Concat(Enemies.GetValueOrDefault(map, [])).Select(n => (double)n.Z)
        .Concat(All.Values.SelectMany(q => q.Goals).Where(g => g.Map == map && g.Place is { Length: > 2 }).Select(g => (double)g.Place![2]))
        .DefaultIfEmpty(double.MaxValue).Min();
    /// <summary>One of our own things stands somewhere else from now on, or is new there.</summary>
    internal static void Put(int map, Npc npc) => Npcs[map] = [.. On(map).Where(n => n.Uid != npc.Uid), npc];
    internal static void Take(int map, long uid) => Npcs[map] = [.. On(map).Where(n => n.Uid != uid)];
    public static readonly Dictionary<int, Npc[]> Rivals; // those of them who are not always there, by map
    static readonly ILookup<(int Map, int Tid), int> Givers; // the quests somebody has to give
    static readonly HashSet<(int Map, int Tid)> Speakers;    // everybody who gives a quest, takes it or is asked for in one
    static readonly HashSet<int> Things;                     // what is only there to be used for a quest

    static Quests()
    {
        var c = Content.Load<File>("quests.json");
        All = c.Quests;
        Dictionary<int, Npc[]> Stand(Dictionary<int, Dictionary<int, NpcEntry>> maps, long uid) =>
            maps.ToDictionary(m => m.Key, m => m.Value.Select(n => new Npc(n.Key, uid + n.Key, n.Value.Place[0], n.Value.Place[1], n.Value.Place[2], n.Value.Place[3], n.Value.Template, n.Value.Level, n.Value.From) { Size = Config.Now.Enemies.HealthOf(n.Value.Rank), Rank = n.Value.Rank, Kind = n.Value.Kind }).ToArray());
        Npcs = Stand(c.Npcs, 100_000).ToDictionary(m => m.Key, m => m.Value.Select(n => Origin.Moved(m.Key, n)).ToArray());
        // Gathering nodes, crafting tables and trainers. An NPC a map has already is not put there a second time.
        long craft = Crafting.FirstUid;
        foreach (var (map, stands) in Crafting.Stands)
        {
            var here = Npcs.GetValueOrDefault(map, []);
            Npcs[map] = [.. here, .. stands.Where(s => here.All(n => n.Tid != s.Tid)).Select(s => new Npc(s.Tid, ++craft, s.Place[0], s.Place[1], s.Place[2], s.Place[3], s.Template, From: "guess") { Loose = Crafting.IsNode(map, s.Tid) }).Select(n => n.Loose ? n : Origin.Moved(map, n))];
        }
        Givers = All.Where(q => q.Value.AcceptNpc != 0).ToLookup(q => (q.Value.Map, q.Value.AcceptNpc), q => q.Key);
        Speakers = [.. All.Values.SelectMany(q => q.Goals.Where(Spoken).SelectMany(g => g.Tids.Select(t => (g.Map, t))).Append((q.Map, q.AcceptNpc)).Append((q.SubmitMap, q.SubmitNpc)))];
        var people = Speakers.Select(s => s.Tid).ToHashSet();
        Things = [.. All.Values.SelectMany(q => q.Goals).Where(g => g.Kind == "TargetGear").SelectMany(g => g.Tids).Where(t => !people.Contains(t))];
        // Of the same person under two numbers only one is shown, see Quests.Doubles.cs
        bool InTurns(Npc a, Npc b) => a.Text("prop_base_name") is { Length: > 0 } name && name == b.Text("prop_base_name") && !Things.Contains(a.Tid) && !Things.Contains(b.Tid) && a.Uid < Crafting.FirstUid && b.Uid < Crafting.FirstUid;
        if (Origin.IsThere) foreach (int map in Npcs.Keys.ToArray()) Npcs[map] = Origin.SideBySide(Npcs[map], InTurns);
        var uses = All.SelectMany(q => q.Value.Goals.SelectMany(g => g.Tids.Select(t => (g.Map, t))).Append((q.Value.Map, q.Value.AcceptNpc)).Append((q.Value.SubmitMap, q.Value.SubmitNpc)).Select(who => (Who: who, Quest: q.Key))).ToLookup(x => x.Who, x => x.Quest);
        var doubles = Npcs.Where(m => m.Key != HomeRules.Map).ToDictionary(m => m.Key, m => DoublesAmong(m.Key, m.Value, uses));
        foreach (var (map, here) in Npcs.ToArray())
        {
            var several = doubles.GetValueOrDefault(map, []);
            var second = several.SelectMany(d => d.Skip(1)).Select(n => n.Uid).ToHashSet();
            var name = several.SelectMany(d => d).ToDictionary(n => n.Uid, n => n.Text("prop_base_name"));
            Npcs[map] = Crowd.Spread(here, Travel.Maps.TryGetValue(map, out var m) && Travel.Stations.TryGetValue(m.Station, out var s) && s.Place.Map == map ? s.Place : null,
                n => Shops.Sells(map, n.Tid) ? 0 : n.Uid >= Crafting.FirstUid ? 1 : n.Text("prop_base_name") != "" ? 2 : 3, (x, y, z, far) => Floor.Around(map, x, y, z, far),
                n => n.From is "guide" or "hand" or Origin.Here ? 0 : HasService(map, n.Tid) ? 1 : second.Contains(n.Uid) ? int.MaxValue : 1_000_000 - uses[(map, n.Tid)].Count(), n => name.GetValueOrDefault(n.Uid));
        }
        // A quest can ask for the entrance of a dungeon too. It stands there once, as the one that opens, otherwise the click goes to the other.
        foreach (var here in Dungeons.Portals.GroupBy(p => p.Map))
        {
            var doors = here.Where(p => Dungeons.Behind(p.Npc.Uid) > 0).Select(p => p.Npc.Tid).ToHashSet();
            Npcs[here.Key] = [.. Npcs.GetValueOrDefault(here.Key, []).Where(n => !doors.Contains(n.Tid)), .. here.Select(p => p.Npc)];
        }
        // Those of the homes come instead of what the quests put there, a click finds them by their own number.
        foreach (var here in HomeRules.Npcs.GroupBy(p => p.Map)) Npcs[here.Key] = [.. Npcs.GetValueOrDefault(here.Key, []).Where(n => here.All(h => h.Npc.Tid != n.Tid)), .. here.Select(p => p.Npc)];
        // Where they stand now. Those of the homes have taken the place of some.
        Doubles = doubles.ToDictionary(m => m.Key, m => m.Value.Select(d => d.Select(n => On(m.Key).FirstOrDefault(o => o.Uid == n.Uid)).OfType<Npc>().ToArray()).Where(d => d.Length > 1).ToArray());
        Lasting = [.. Doubles.SelectMany(m => m.Value.SelectMany(d => d).Where(n => HasService(m.Key, n.Tid)).Select(n => (m.Key, n.Uid)))];
        Enemies = Settled(Stand(c.Enemies, 0));
        long next = 2_000_000; // the same kind can stand on several maps, so each one gets a number of its own
        foreach (var here in Enemies.Values) for (int i = 0; i < here.Length; i++) here[i] = here[i] with { Uid = ++next };
        foreach (var (map, here) in Enemies) for (int i = 0; i < here.Length; i++) here[i] = here[i] with { Meek = here[i].From != Origin.Here && Crowd.IsNear(On(map), here[i]) };
        var wanted = All.Values.SelectMany(q => q.Goals).Where(g => g.Hunt).SelectMany(g => g.Tids.Select(t => (Key: (g.Map, Tid: t), Goal: g))).ToLookup(w => w.Key, w => w.Goal);
        foreach (var (map, here) in Enemies.Where(m => !Dungeons.All.ContainsKey(m.Key)))
        {
            var peaceful = On(map).Where(n => !World.IsHostile(n.Int("prop_npc_org"))).Select(n => n.Text("prop_base_name")).Where(name => name != "").ToHashSet();
            for (int i = 0; i < here.Length; i++)
                if (peaceful.Contains(here[i].Text("prop_base_name")) && wanted[(map, here[i].Tid)].ToArray() is [{ Tids.Length: 1 } goal])
                {
                    here[i] = here[i] with { Rival = true, Meek = true };
                    // It waits where the quest leads.
                    if (goal.Place is { Length: >= 3 } p) here[i] = here[i] with { X = p[0], Y = p[1], Z = p[2], Face = p.Length > 3 ? p[3] : here[i].Face };
                }
        }
        Rivals = Enemies.Select(m => (m.Key, Here: m.Value.Where(n => n.Rival).ToArray())).Where(m => m.Here.Length > 0).ToDictionary(m => m.Key, m => m.Here);
        Multiply();
    }

    /// <summary>
    /// The enemies of the open world as the original had them: each kind in all of its places. Ours only knows one place for each kind a quest asks for. Those the original does not have there, because a script called
    /// them, stay where they are. The tables say nothing that fits about levels, so the others have the one most of this map have.
    /// </summary>
    static Dictionary<int, Npc[]> Settled(Dictionary<int, Npc[]> ours)
    {
        const int Wary = 16; // prop_npc_org of those who leave everybody alone until somebody attacks them
        foreach (var (map, plan) in Origin.Maps)
        {
            if (Dungeons.All.ContainsKey(map) || plan.Crew.Length == 0) continue;
            var here = ours.GetValueOrDefault(map, []);
            var known = here.DistinctBy(n => n.Tid).ToDictionary(n => n.Tid);
            int usual = here.Length > 0 ? here.Select(n => n.Level).Order().ElementAt(here.Length / 2) : All.Values.Where(q => q.Map == map).Select(q => q.Level).Order().ToArray() is { Length: > 0 } levels ? levels[levels.Length / 2] : Levels.First;
            long band = 1_000_000_000L + map * 1000L;
            var walks = Origin.Patrols(plan, () => ++band, _ => 0);
            var crew = plan.Crew.Where(f => Origin.LookOf(f.Tid) is not null && !Content.InMausoleum.ContainsKey((map, f.Tid))).Select(f => // the vision of the first map has its own places
           
            {
                var look = Origin.LookOf(f.Tid)!;
                int rank = look.TryGetValue("rank", out var r) ? r.GetInt32() : 0;
                var like = known.GetValueOrDefault(f.Tid) ?? new Npc(f.Tid, 0, 0, 0, 0, 0, look, usual) { Size = Config.Now.Enemies.HealthOf(rank), Rank = rank, Kind = look.TryGetValue("kind", out var k) ? k.GetInt32() : 0 };
                return like with
                {
                    X = f.At[0], Y = f.At[1], Z = f.At[2], Face = f.At[3], From = Origin.Here, Roams = f.Wander, Walks = walks(f), Stretch = f.Size,
                    Meek = like.Meek || like.Int("prop_npc_org") == Wary,
                };
            }).ToArray();
            var there = crew.Select(n => n.Tid).ToHashSet();
            ours[map] = [.. here.Where(n => !there.Contains(n.Tid)), .. crew];
        }
        return ours;
    }

    /// <summary>A place next to an NPC, on the current map if it stands there. For testing.</summary>
    public static Place? Near(int tid, int map)
    {
        foreach (int m in Npcs.Keys.OrderBy(m => m != map))
            if (On(m).FirstOrDefault(n => n.Tid == tid) is { } n) return new(m, n.X + 100, n.Y, n.Z, 180);
        return null;
    }

    /// <summary>Quest progress of one character. Saved as part of the character.</summary>
    public sealed class State(int vocation)
    {
        public int Vocation => vocation;
        public int Level = Levels.First;
        public int JustDone; // finished since the last look, for the tasks of the guild
        public readonly HashSet<int> Done = [];
        public readonly Dictionary<int, (int Day, int Count, bool Claimed)> Residence = [];
        public readonly Dictionary<int, int> Active = [];
        public readonly Dictionary<int, int> Got = []; // reached goals of the active quests, one bit each
        public readonly Dictionary<(int Quest, int Goal), int> Some = []; // how far those are that want several, see Quests.Errands.cs
        public readonly HashSet<int> Moved = []; // those that have gone on since the last look, see Game.OfferWay
        public readonly HashSet<int> Seen = [];     // cutscenes of quests that have played, by their number
        public readonly HashSet<int> Finished = []; // quests handed in whose cutscenes may still have to play, see Game.Story
        public int Biography;                        // the one that is running, see Biographies
        public readonly HashSet<int> Round = [];     // its quests done in this run. Done keeps what was done ever
        public readonly Dictionary<int, int> Told = []; // how many times each biography was played to the end
        public (int Week, int Count, int Day) Weekly; // biographies of the day in this week, and when the last one was
        public HashSet<int>? Open;                   // the biographies the client knows to be open. Null before it was told, not saved
        public readonly Reputations.State Standing = new(vocation);
        public int Day, DayQuest;                    // for which day it was told those of the day
        public readonly SortedDictionary<int, long> Marks = []; // by biography: the time online when the step its own condition counts from was taken
        public HashSet<int> Unmet = [];              // own conditions the client was told are not met yet, not saved
        public bool Has(int id, int goal) => Active.GetValueOrDefault(id) == Ready || (Got.GetValueOrDefault(id) & 1 << goal) != 0;

        /// <summary>One more for a goal. True if that was the last one.</summary>
        public bool OneMore(int id, int goal)
        {
            int n = Some.GetValueOrDefault((id, goal)) + 1;
            if (n < All[id].Goals[goal].Count) { Some[(id, goal)] = n; return false; }
            Some.Remove((id, goal));
            return true;
        }
        public void Forget(int id) { foreach (var key in Some.Keys.Where(k => k.Quest == id).ToArray()) Some.Remove(key); }

        public static State From(LuaTable? t, int vocation)
        {
            var s = new State(vocation);
            foreach (var x in (t?["done"] as LuaTable)?.Array ?? []) s.Done.Add((int)(long)x!);
            foreach (var x in (t?["seen"] as LuaTable)?.Array ?? []) s.Seen.Add((int)(long)x!);
            foreach (var row in (t?["residence"] as LuaTable)?.Array ?? [])
                if (row is LuaTable { Array: [long id, long day, long count, long claimed] })
                    s.Residence[(int)id] = ((int)day, (int)count, claimed == 1);
            foreach (var x in (t?["active"] as LuaTable)?.Array ?? [])
            {
                var a = ((LuaTable)x!).Array; int id = (int)(long)a[0]!;
                if (!All.ContainsKey(id)) continue; // no longer part of the game data
                s.Active[id] = (int)(long)a[1]!;
                if (a.Count > 2) s.Got[id] = (int)(long)a[2]!;
                foreach (var (i, n) in ((a.ElementAtOrDefault(3) as LuaTable)?.Array ?? []).Index()) if (n is long some and > 0 && i < All[id].Goals.Length) s.Some[(id, i)] = (int)Math.Min(some, All[id].Goals[i].Count - 1);
                s.Moved.Add(id);
            }
            foreach (var row in (t?["biographies"] as LuaTable)?.Array ?? [])
                if (row is LuaTable { Array: [long id, long times, long running] })
                {
                    if (times > 0) s.Told[(int)id] = (int)times;
                    if (running == 1 && Biographies.List.ContainsKey((int)id)) s.Biography = (int)id;
                }
            foreach (var x in (t?["round"] as LuaTable)?.Array ?? []) if (Biographies.Of((int)(long)x!) is var of && of == s.Biography && of != 0) s.Round.Add((int)(long)x!);
            foreach (var row in (t?["marks"] as LuaTable)?.Array ?? [])
                if (row is LuaTable { Array: [long id, long since] }) s.Marks[(int)id] = since;
            if ((t?["weekly"] as LuaTable)?.Array is [LuaTable { Array: [long week, long played, long last] }]) s.Weekly = ((int)week, (int)played, (int)last);
            s.Standing.Load(t);
            s.CatchUp();
            return s;
        }

        /// <summary>
        /// A newer server can have a quest in the middle of a chain that was missing before. Whoever is already past it has it done, without a reward:
        /// otherwise it would begin late, or hold up what comes after it.
        /// </summary>
        void CatchUp()
        {
            var open = new Queue<int>(Done.Concat(Active.Keys));
            while (open.TryDequeue(out int id))
                if (All.TryGetValue(id, out var q) && !q.AnyPre)
                    foreach (int p in q.Pre)
                        if (ForMe(All[p]) && !Active.ContainsKey(p) && Done.Add(p)) open.Enqueue(p);
            if (Biography == 0) return;
            open = new(Round.Concat(Active.Keys.Where(id => Biographies.Of(id) == Biography)));
            while (open.TryDequeue(out int id))
                if (All.TryGetValue(id, out var q) && !q.AnyPre)
                    foreach (int p in q.Pre)
                        if (ForMe(All[p]) && !Active.ContainsKey(p) && Round.Add(p)) open.Enqueue(p);
        }

        public LuaTable Save() => Standing.Save(new LuaTable())
            .Set("seen", new LuaTable([.. Seen.Order().Select(x => (object?)(long)x)]))
            .Set("residence", new LuaTable([.. Residence.Select(r => (object?)new LuaTable((long)r.Key, (long)r.Value.Day, (long)r.Value.Count, r.Value.Claimed ? 1L : 0L))]))
            .Set("biographies", new LuaTable([.. Told.Keys.Append(Biography).Where(b => b != 0).Distinct().Order().Select(b => (object?)new LuaTable((long)b, (long)Told.GetValueOrDefault(b), b == Biography ? 1L : 0L))]))
            .Set("marks", new LuaTable([.. Marks.Select(m => (object?)new LuaTable((long)m.Key, m.Value))]))
            .Set("round", new LuaTable([.. Round.Order().Select(x => (object?)(long)x)]))
            .Set("weekly", Weekly.Week == 0 ? new LuaTable() : new LuaTable(new LuaTable((long)Weekly.Week, (long)Weekly.Count, (long)Weekly.Day)))
            .Set("done", new LuaTable([.. Done.Order().Select(x => (object?)(long)x)]))
            .Set("active", new LuaTable([.. Active.Select(a => (object?)(Some.Keys.Any(k => k.Quest == a.Key)
                ? new LuaTable((long)a.Key, (long)a.Value, (long)Got.GetValueOrDefault(a.Key), new LuaTable([.. All[a.Key].Goals.Select((_, i) => (object?)(long)Some.GetValueOrDefault((a.Key, i)))]))
                : new LuaTable((long)a.Key, (long)a.Value, (long)Got.GetValueOrDefault(a.Key))))]));

        public bool ForMe(Quest q) => (q.Vocations & 1 << vocation) != 0;

        public bool CanAccept(int id)
        {
            if (Biographies.Of(id) is not 0 and var biography) return biography == Biography && InRound(id);
            if (!All.TryGetValue(id, out var q) || Done.Contains(id) || Active.ContainsKey(id) || !ForMe(q) || q.Level > Level || q.Mutex.Any(Done.Contains)) return false;
            var pre = q.Pre.Where(p => ForMe(All[p])).ToArray(); // quests of other classes do not count
            return pre.Length == 0 || (q.AnyPre ? pre.Any(Done.Contains) : pre.All(Done.Contains));
        }

        /// <summary>For testing: everything before a quest counts as done, and the quest itself is new again. False if it belongs to another class.</summary>
        public bool Renew(int id)
        {
            if (!All.TryGetValue(id, out var q) || !ForMe(q)) return false;
            var before = new Stack<int>(q.Pre);
            while (before.TryPop(out int p))
                if (All.TryGetValue(p, out var one) && ForMe(one) && Done.Add(p)) { Active.Remove(p); Got.Remove(p); foreach (int more in one.Pre) before.Push(more); }
            foreach (int gone in q.Mutex.Append(id)) { Done.Remove(gone); Active.Remove(gone); Got.Remove(gone); }
            Level = Math.Max(Level, q.Level);
            if (Biographies.Of(id) is not 0 and var story) // it only goes on while its story is the one being told
            {
                foreach (int other in Active.Keys.Where(a => Biographies.Of(a) != 0).ToArray()) { Active.Remove(other); Got.Remove(other); }
                Biography = story;
                Round.Clear();
                var (told, seen) = (new Stack<int>(q.Pre), new HashSet<int>());
                while (told.TryPop(out int p)) if (seen.Add(p) && All.TryGetValue(p, out var one)) { if (ForMe(one)) Round.Add(p); foreach (int more in one.Pre) told.Push(more); }
            }
            return true;
        }

        /// <summary>The quests of a biography follow each other within one run. Their level does not count, the biography has one of its own.</summary>
        bool InRound(int id)
        {
            var q = All[id];
            if (Round.Contains(id) || Active.ContainsKey(id) || !ForMe(q) || q.Mutex.Any(Round.Contains)) return false;
            var pre = Before(q);
            return pre.Length == 0 || (q.AnyPre ? pre.Any(Round.Contains) : pre.All(Round.Contains));
        }

        /// <summary>What has to be done first. In place of a step for other classes the ones in front of it count, or the end of the story would be offered at its beginning.</summary>
        int[] Before(Quest q)
        {
            var (found, seen, open) = (new List<int>(), new HashSet<int>(), new Queue<int>(q.Pre));
            while (open.TryDequeue(out int p))
                if (!seen.Add(p)) continue;
                else if (ForMe(All[p])) found.Add(p);
                else foreach (int earlier in All[p].Pre) open.Enqueue(earlier);
            return [.. found];
        }
    }

    /// <summary>What the client knows about a quest, whether the player has it or only reads of it.</summary>
    static LuaTable About(State s, int id)
    {
        var q = All[id];
        var t = new LuaTable()
            .Set("Name", new LText(q.Name)).Set("Description", new LText(q.Description)).Set("Summary", "")
            .Set("FinishTraceHint", q.Hint.Length > 0 ? new LText(q.Hint) : "")
            .Set("Type", 1).Set("IconType", IconOf(id)).Set("Lv", Math.Max(q.Level, Levels.First)).Set("LimitLvMin", Math.Max(q.Level, 1)).Set("LimitCamp", 0)
            .Set("SubmitID", q.SubmitNpc).Set("SceneID", q.Map << 4).Set("SubmitSceneID", q.SubmitMap << 4)
            .Set("AutoAcceptID", All.FirstOrDefault(n => n.Value.AcceptNpc == 0 && n.Value.Pre.Contains(id)).Key)
            .Set("AutoSubmit", q.SubmitNpc == 0 ? 1 : 0).Set("Repeat", 0).Set("NpcDifficulty", 0xFFFF).Set("CanGiveup", MayGiveUp(id)) // at any difficulty of a dungeon, one bit each: with 0 the client marks nobody for the quest
            .Set("LimitQuestIDs", new LuaTable()).Set("LimitPreMainIDs", new LuaTable());
        foreach (var (k, v) in Reward(id, s).Hash) t.Set(k, v);
        foreach (var kind in q.Goals.GroupBy(g => g.Kind))
            foreach (var (i, g) in kind.Index())
            {
                var goal = new LuaTable().Set("Num", g.Count).Set("Max", g.Count).Set("Description", new LText(g.Text ?? Wanted(q, g))).Set("Hint", "0").Set("TraceScene", g.Map << 4);
                // Whom the client marks for it: the name of an enemy, the shine of a thing. Without the list it fails at every NPC while such a quest is open.
                LuaTable tids = new([.. g.Tids.Select(n => (object?)(long)n)]);
                if (g.Kind is "TargetMonster" or "TargetGear") goal.Set("IDs", tids);
                else if (g.Item != 0) goal.Set("ID", (long)g.Item).Set("NpcIDs", tids).Set("TraceNpcs", new LuaTable(tids, new LuaTable())); // the client shows the thing beside the line, to be used by a click
                else if (g.Tids.Length > 0) goal.Set("Npc", g.Tids[0]).Set("TraceNpcs", new LuaTable(tids, new LuaTable()));
                t.Set(g.Kind + (i + 1), goal);
            }
        return t;
    }

    static LuaTable Record(State s, int id) =>
        new LuaTable().Set("ID", id).Set("status", s.Active[id]).Set("blacklist_npc", new LuaTable()).Set("templ", About(s, id)).Set("progress", Progress(s, id));

    /// <summary>Whether the button in the quest window is there for it: somebody has to offer the quest again. A real boolean, a 0 would be a yes for the client.</summary>
    static bool MayGiveUp(int id) => All[id].AcceptNpc != 0;

    /// <summary>The player gives a quest up. Its progress is gone, and whoever gave it offers it again.</summary>
    public static async Task GiveUp(Connection c, State s, int id, CancellationToken stop)
    {
        if (!s.Active.ContainsKey(id) || !MayGiveUp(id)) return;
        s.Active.Remove(id);
        s.Got.Remove(id);
        s.Forget(id);
        s.Moved.Remove(id);
        c.Log($"Quest {id} given up");
        await c.Send(stop, GivenUp, id);
        await SendAcceptable(c, s, stop);
    }

    /// <summary>Where an enemy is that the client wants to show beside the map. An NPC has no place of its own there, the client sees him.</summary>
    public static Task Find(Connection c, long uid, LuaTable? where, CancellationToken stop) => c.Send(stop, Whereabouts, uid, where);

    /// <summary>Somebody clicks on the name of a quest in the chat.</summary>
    public static async Task Tell(Connection c, State s, int id, CancellationToken stop)
    {
        if (All.ContainsKey(id)) await c.Send(stop, Link, About(s, id).Set("ID", id));
    }

    /// <summary>The kind of a quest for the client's pictures: 1 is a quest of the story, 3 one of a biography.</summary>
    static int IconOf(int id) => Biographies.Of(id) != 0 ? 3 : 1;

    /// <summary>The line of a goal. The hint of the scripted quests is about the time after them, so their steps show the name of the NPC.</summary>
    static string Wanted(Quest q, Goal g) => g.Step > 0 && On(g.Map).FirstOrDefault(n => g.Tids.Contains(n.Tid))?.Text("prop_base_name") is { Length: > 0 } name ? name
        : g.Step > 0 && q.Hint.Length == 0 ? q.Name : q.Hint;

    static LuaTable Progress(State s, int id)
    {
        var p = new LuaTable();
        foreach (var kind in All[id].Goals.Index().GroupBy(g => g.Item.Kind))
            p.Set(kind.Key, new LuaTable([.. kind.Select(g => (object?)(s.Has(id, g.Index) ? g.Item.Count : s.Some.GetValueOrDefault((id, g.Index))))]));
        return p;
    }

    /// <summary>Called while the player walks: has it reached the place of a quest?</summary>
    public static async Task<bool> Arrive(Connection c, State s, CancellationToken stop)
    {
        var at = c.Place;
        foreach (var (id, status) in s.Active)
        {
            if (status != Accepted) continue;
            foreach (var (i, g) in All[id].Goals.Index())
                if (g.Walk && g.Map == at.Map && !s.Has(id, i) && IsAt(g, at))
                {
                    await Reached(c, s, id, i, stop);
                    return true; // the list may have changed
                }
        }
        return false;
    }

    /// <summary>The player took part in defeating an enemy.</summary>
    public static async Task<bool> Defeated(Connection c, State s, int tid, CancellationToken stop)
    {
        bool any = false;
        foreach (int id in s.Active.Where(a => a.Value == Accepted).Select(a => a.Key).ToArray())
            foreach (var (i, g) in All[id].Goals.Index())
                if (g.Hunt && g.Tids.Contains(tid) && s.Active.GetValueOrDefault(id) == Accepted && !s.Has(id, i)) { await Reached(c, s, id, i, stop); any = true; }
        return any;
    }

    static async Task Reached(Connection c, State s, int id, int goal, CancellationToken stop)
    {
        var q = All[id];
        int got = s.Got.GetValueOrDefault(id);
        if (s.OneMore(id, goal)) got = s.Got[id] = got | 1 << goal;
        if (got == (1 << q.Goals.Length) - 1) s.Active[id] = Ready;
        s.Moved.Add(id);
        await c.Send(stop, 100, new LuaTable().Set("ID", id).Set("status", s.Active[id]).Set("progress", Progress(s, id)));
        if (s.Active[id] == Ready) Tell(c, id, q.Acts?.Finished);
        if (s.Active[id] == Ready && q.SubmitNpc == 0) await Finish(c, s, id, stop);
    }

    /// <summary>After the player: the NPCs, then all quests and the bit field of the finished ones.</summary>
    public static async Task Enter(Connection c, State s, CancellationToken stop, Func<Npc, bool>? hidden = null, LuaTable[]? activities = null, int[]? finished = null)
    {
        var here = hidden is null ? On(c.Place.Map) : [.. On(c.Place.Map).Where(n => !hidden(n))];
        c.Talks.Nicks.Clear();
        foreach (var n in here)
        {
            await c.SendFrame(World.SyncEnter, World.EnterNpc(n, nick: Nickname(c, n)), stop);
            await c.SendFrame(World.SyncEnterFinish, World.EnterFinish(n.Uid), stop);
            if (World.Posed(n) is { } pose) await c.SendFrame(World.SyncUpdate, pose, stop);
            c.Show(n.Uid);
        }
        c.Log($"→ {here.Length} NPCs appear");
        var bits = new long[FinishWords];
        foreach (int id in Biographies.Done(s).Concat(finished ?? [])) bits[(id - 1) / 64] |= 1L << ((id - 1) % 64);
        await c.Send(stop, 154, new LuaTable([.. s.Active.Select(a => (object?)Record(s, a.Key)), .. activities ?? []]), new LuaTable([.. bits.Select(b => (object?)b)]));
        // A character saved before these quests existed has finished the quest in front of them already.
        foreach (var (id, q) in All) if (q.AcceptNpc == 0 && (q.Pre.Length > 0 || Biographies.Of(id) != 0) && s.CanAccept(id)) await Accept(c, s, id, stop);
        await SendAcceptable(c, s, stop);
        if (On(c.Place.Map).Where(n => Things.Contains(n.Tid)).Select(n => (object?)(long)n.Tid).Distinct().ToArray() is { Length: > 0 } things) await c.Send(stop, QuestThings, new LuaTable(things)); // also those that come later
    }

    /// <summary>To the client: the sign above one NPC, the signs above several, and which NPCs are things for quests. Those shine while a quest needs them, and cannot be clicked otherwise.</summary>
    public const int Sign = 42, Signs = 596, QuestThings = 73;

    /// <summary>Whether somebody has sent the player on his way for this quest: gave it, was asked for in it, or took the one before.</summary>
    public static bool Sends(int id, int tid, int map) => All[id] is var q && (q.AcceptNpc == tid && q.Map == map || q.Goals.Any(g => g.Map == map && g.Tids.Contains(tid))
        || q.Pre.Any(p => All.TryGetValue(p, out var before) && before.SubmitNpc == tid && before.SubmitMap == map));

    static bool Spoken(Goal g) => g.Kind is "TargetDialog" or "TargetCustom"; // see Goal: here the scripted ones are done by talking too

    public const int Asked = 5;

    /// <summary>
    /// The sign above an NPC (prop_sys_quest_status): 4 takes a finished quest, 5 is asked for in one, 3 has a new one, 2 waits for one to be finished, 0 has none.
    /// The client also knows 1, a quest that cannot be accepted yet, and other colours: the kind of the quest times 16 on top.
    /// </summary>
    public static int SignOf(State s, int map, int tid)
    {
        const int Biography = 48; // the client has such signs for one of a biography that is new or finished
        int sign = 0;
        foreach (var (id, status) in s.Active)
        {
            var q = All[id];
            bool takes = q.SubmitMap == map && q.SubmitNpc == tid;
            if (takes && status == Ready) return Biographies.Of(id) != 0 ? 4 + Biography : 4;
            if (status == Accepted && q.Goals.Index().Any(g => Spoken(g.Item) && g.Item.Map == map && g.Item.Tids.Contains(tid) && !s.Has(id, g.Index))) sign = Asked;
            else if (takes && sign == 0) sign = 2;
        }
        return sign == Asked || Givers[(map, tid)].Where(s.CanAccept).OrderBy(id => Biographies.Of(id) != 0).Cast<int?>().FirstOrDefault() is not { } offered ? sign : Biographies.Of(offered) != 0 ? 3 + Biography : 3;
    }

    /// <summary>Everybody on a map who has a sign.</summary>
    public static List<(Npc Npc, int Sign)> Signed(State s, int map) =>
        [.. On(map).Where(n => Speakers.Contains((map, n.Tid))).DistinctBy(n => n.Uid).Select(n => (n, SignOf(s, map, n.Tid))).Where(n => n.Item2 != 0)];

    /// <summary>The signs of these NPCs by their number, also none for those who had one before.</summary>
    public static LuaTable SignsAbove(int map, IReadOnlyDictionary<long, int> signs, IEnumerable<long> uids)
    {
        var t = new LuaTable();
        var here = On(map).Where(n => Speakers.Contains((map, n.Tid))).Select(n => n.Uid).ToHashSet();
        foreach (long uid in uids.Distinct()) if (here.Contains(uid)) t.Set(uid, (long)signs.GetValueOrDefault(uid));
        return t;
    }

    public static Task SendAcceptable(Connection c, State s, CancellationToken stop, long? map = null)
    {
        long scene = map ?? c.Place.Map;
        var t = new LuaTable();
        foreach (var (id, q) in All)
        {
            if (q.AcceptNpc == 0 || q.Map != scene || !s.CanAccept(id)) continue;
            if (On(q.Map).FirstOrDefault(n => n.Tid == q.AcceptNpc) is not { } npc) continue;
            // Both maps skip entries without a position in array slot 1.
            var point = new LuaTable().Set("fX", (double)npc.X).Set("fY", (double)npc.Y).Set("fZ", (double)npc.Z)
                .Set("area", Areas.At(q.Map, npc.X, npc.Y)).Set("uid", npc.Uid).Set("tid", npc.Tid);
            t.Set(id, new LuaTable(point).Set("npc", npc.Tid).Set("name", new LText(q.Name)).Set("icon_type", IconOf(id)).Set("acceptable", true));
        }
        return c.Send(stop, 546, scene, t);
    }

    /// <summary>The player talks to an NPC or uses an object.</summary>
    public static async Task<bool> Interact(Connection c, State s, long uid, CancellationToken stop, bool activeOnly = false, int chosen = 0)
    {
        int map = c.Place.Map;
        if (On(map).FirstOrDefault(n => n.Uid == uid) is not { } npc) return true;
        var offers = Offers(s, map, npc, activeOnly).ToArray();
        if (!activeOnly && chosen == 0 && offers.Length > 0 && Shops.WordFor(map, npc.Tid) is { } goods && await AskWhat(c, npc, [.. offers.Select(o => o.Id)], goods, stop)) return true;
        foreach (var (id, what, goal) in offers)
        {
            if (chosen != 0 && id != chosen) continue;
            var q = All[id];
            switch (what)
            {
                case Offer.Step:
                    await Reached(c, s, id, goal, stop);
                    // Often the same NPC also takes the quest
                    if (s.Active.GetValueOrDefault(id) == Ready && q.SubmitMap == map && q.SubmitNpc == npc.Tid) await Dialog(c, s, "quest_submit", id, q.Submit, npc, stop);
                    return true;
                case Offer.Submit: await Dialog(c, s, "quest_submit", id, q.Submit, npc, stop); return true;
                default: await Dialog(c, s, "quest_accept", id, q.Accept, npc, stop); return true;
            }
        }
        return !activeOnly && chosen == 0 && await Shops.Show(c, uid, stop); // false: nothing for quests or goods here
    }

    enum Offer { Step, Submit, Accept }

    /// <summary>What somebody has for a player: a step of a quest he is on, one he can hand in, then one he can begin.</summary>
    static IEnumerable<(int Id, Offer What, int Goal)> Offers(State s, int map, Npc npc, bool activeOnly)
    {
        foreach (var (id, status) in s.Active)
        {
            var q = All[id];
            if (status == Accepted && q.Goals.Index().FirstOrDefault(g => !g.Item.Hunt && g.Item.Item == 0 && g.Item.Map == map && g.Item.Tids.Contains(npc.Tid) && !s.Has(id, g.Index), (-1, null!)) is { Index: >= 0 } step) yield return (id, Offer.Step, step.Index);
            if (status == Ready && q.SubmitMap == map && q.SubmitNpc == npc.Tid) yield return (id, Offer.Submit, 0);
        }
        if (activeOnly) yield break;
        foreach (var (id, q) in All) if (q.AcceptNpc == npc.Tid && q.Map == map && s.CanAccept(id)) yield return (id, Offer.Accept, 0);
    }

    /// <summary>
    /// Somebody who sells something and has quests too asks what it shall be. The window is the client's (modules/dialog, as with the warehouse keeper). Which words the original had in it is
    /// not known, his own line fits if there is one. Whoever clicks again without an answer gets the first quest, so that nobody is kept from anything.
    /// </summary>
    static async Task<bool> AskWhat(Connection c, Npc who, int[] quests, string goods, CancellationToken stop)
    {
        long uid = who.Uid;
        if (c.Keeper is { } asked && asked.Uid == uid && Environment.TickCount64 - asked.At < SharedBank.Patience) { c.Keeper = null; return false; }
        c.Keeper = (uid, Environment.TickCount64);
        static LuaTable Entry(object text, string data) => new LuaTable().Set("text", text).Set("data", data);
        object words = Sayings.Of(who.Tid) is { } own ? new LText(Sayings.Choose(own, Random.Shared.NextDouble()).Text) : "What can I do for you?";
        await c.Send(stop, SharedBank.Choice, words, new LuaTable(), new LuaTable([.. quests.Distinct().Select(id => (object?)Entry(new LText(All[id].Name), $"{OfQuest}{id}")), Entry(goods, OfGoods)]), "npc", uid);
        return true;
    }

    const string OfQuest = "quest ", OfGoods = "goods";

    /// <summary>The answer to <see cref="AskWhat"/>.</summary>
    public static async Task Chosen(Connection c, State s, long uid, string answer, CancellationToken stop)
    {
        if (answer == OfGoods) await Shops.Show(c, uid, stop);
        else if (answer.StartsWith(OfQuest, StringComparison.Ordinal) && int.TryParse(answer.AsSpan(OfQuest.Length), out int id) && id > 0) await Interact(c, s, uid, stop, chosen: id);
    }

    static Task Dialog(Connection c, State s, string action, int id, string? text, Npc npc, CancellationToken stop) =>
        c.Send(stop, 356, action, id, new LText(All[id].Name), 1, npc.Uid, npc.Tid, text is null ? "" : new LText(text), Reward(id, s), null, null);

    public static async Task Accept(Connection c, State s, int id, CancellationToken stop)
    {
        if (!s.CanAccept(id)) { c.Log($"Quest {id} cannot be accepted right now"); return; }
        var q = All[id];
        int status = s.Active[id] = q.Goals.Length > 0 ? Accepted : Ready;
        s.Moved.Add(id);
        await c.Send(stop, 636, Record(s, id));
        Tell(c, id, q.Acts?.Accepted);
        if (status == Ready) Tell(c, id, q.Acts?.Finished); // nothing to do in it
        if (status == Ready && q.SubmitNpc == 0) await Finish(c, s, id, stop);
        else await SendAcceptable(c, s, stop);
    }

    public static async Task Submit(Connection c, State s, int id, CancellationToken stop, int chosen = 0)
    {
        if (s.Active.GetValueOrDefault(id) != Ready) { c.Log($"Quest {id} is not complete yet"); return; }
        await Finish(c, s, id, stop, chosen);
    }

    static async Task Finish(Connection c, State s, int id, CancellationToken stop, int chosen = 0)
    {
        s.Active.Remove(id);
        s.Got.Remove(id);
        s.Forget(id);
        s.Moved.Add(id);
        s.Finished.Add(id);
        if (s.Done.Add(id) && c.Items is { } bag)
        {
            s.JustDone++;
            if (c.Mall?.Rules() is { Enabled: true } shop) c.Mall.Pay(shop.QuestCoins);
            bag.Gain(Levels.OfQuest(All[id].Level, bag.Level));
            Give(id, s, bag, chosen);
            s.Standing.Finished(id);
        }
        await c.Send(stop, 480, id);
        if (Biographies.Of(id) is not 0 and var story && story == s.Biography) await Biographies.StepDone(c, s, id, stop);
        else await c.Send(stop, 231, id, true);
        Tell(c, id, All[id].Acts?.Submitted);
        foreach (var (next, q) in All) // quests without a giver begin on their own
            if (q.AcceptNpc == 0 && q.Pre.Contains(id) && s.CanAccept(next)) await Accept(c, s, next, stop);
        await SendAcceptable(c, s, stop);
    }

    /// <summary>The first quest of a biography, which nobody gives.</summary>
    public static async Task Begin(Connection c, State s, CancellationToken stop)
    {
        foreach (var (id, q) in All) if (q.AcceptNpc == 0 && Biographies.Of(id) is not 0 and var story && story == s.Biography && s.CanAccept(id)) await Accept(c, s, id, stop);
        await SendAcceptable(c, s, stop);
    }

    /// <summary>A new level: more quests are open now, some begin on their own.</summary>
    public static async Task Grown(Connection c, State s, int level, CancellationToken stop)
    {
        s.Level = level;
        foreach (var (id, q) in All) if (q.AcceptNpc == 0 && (q.Pre.Length > 0 || Biographies.Of(id) != 0) && s.CanAccept(id)) await Accept(c, s, id, stop);
        await SendAcceptable(c, s, stop);
    }

    /// <summary>Where the player has to go for a quest.</summary>
    public static Task Trace(Connection c, State s, int id, long scene, CancellationToken stop)
    {
        if (!All.TryGetValue(id, out var q)) return Task.CompletedTask;
        bool ready = s.Active.GetValueOrDefault(id) == Ready;
        var open = ready ? [] : q.Goals.Where((g, i) => g.Map == scene && !s.Has(id, i)).ToArray();
        var goals = On((int)scene).Where(n => ready ? scene == q.SubmitMap && n.Tid == q.SubmitNpc : open.Any(g => !g.Hunt && g.Tids.Contains(n.Tid)))
            .Concat(Enemies.GetValueOrDefault((int)scene, []).Where(n => open.Any(g => g.Hunt && g.Tids.Contains(n.Tid)))).ToArray();
        static object? Point(float x, float y, float z, long uid, int tid) => new LuaTable().Set("fX", (double)x).Set("fY", (double)y).Set("fZ", (double)z).Set("area", 0).Set("uid", uid).Set("tid", tid);
        LuaTable Points() => new([.. goals.Select(n => Point(n.X, n.Y, n.Z, n.Uid, n.Tid)),
            .. open.Where(g => (g.Tids.Length == 0 || g.Item != 0) && g.Place is not null).Select(g => Point(g.Place![0], g.Place[1], g.Place[2], 0, 0))]);
        return c.Send(stop, 528, id, scene, new LuaTable().Set("npc_uids", new LuaTable([.. goals.Select(n => (object?)n.Uid)]))
            .Set("points", ready ? new LuaTable() : Points()).Set("regions", new LuaTable()).Set("regions_type", new LuaTable()).Set("icon_type", IconOf(id)).Set("submit", ready ? Points() : new LuaTable()));
    }
}
