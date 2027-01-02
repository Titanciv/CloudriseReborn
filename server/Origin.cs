using System.Text.Json;
using System.Text.Json.Serialization;

namespace CloudriseReborn;

/// <summary>
/// What the tables of the original server say about the maps and enemies of this version (data/content/original.json, made by Content.Original.cs). It is only there on a server whose owner had the second client once,
/// see <see cref="Original"/>. Without it everything stays measured and guessed as before.
/// </summary>
static class Origin
{
    public const string FileName = "original.json";

    /// <summary>Somebody who stands on a map. Modes: the difficulties he is there on, empty for all. Way: the patrol he walks, 0 if none. Wander: how far he strolls around his place.</summary>
    public sealed record Fellow(int Tid, float[] At)
    {
        public int[] Modes { get; init; } = [];
        public int Way { get; init; }
        public int Wander { get; init; }
        /// <summary>The number of his group on this map, 0 if he walks alone, and where he walks in it: how far ahead and how far to the left.</summary>
        public int Band { get; init; }
        public int[] Aside { get; init; } = [];
        /// <summary>A size only for this one, see <see cref="File.Sizes"/>.</summary>
        public double[]? Size { get; init; }
        public bool On(int mode) => Modes.Length == 0 || Modes.Contains(mode);
    }
    /// <summary>The place of a fight: a circle, or a polygon if it has corners. Low and High are heights.</summary>
    public sealed record Place(double X, double Y, double Radius, float[][] Corners, double Low, double High)
    {
        public bool Holds(double x, double y, double z)
        {
            if (z < Low - 100 || z > High + 100) return false;
            if (Corners.Length == 0) return (x - X) * (x - X) + (y - Y) * (y - Y) <= Radius * Radius;
            bool inside = false; // every side somebody crosses on the way out changes it
            for (int i = 0, k = Corners.Length - 1; i < Corners.Length; k = i++)
                if (Corners[i][1] > y != Corners[k][1] > y && x < (Corners[k][0] - Corners[i][0]) * (y - Corners[i][1]) / (Corners[k][1] - Corners[i][1]) + Corners[i][0]) inside = !inside;
            return inside;
        }
    }
    /// <summary>Anybody and anything else: people, portals, levers. Name is what the programs of the original called it.</summary>
    public sealed record Piece(int Tid, float[] At, string Name)
    {
        public int[] Modes { get; init; } = [];
        /// <summary>The floor or wall that is firm as long as it stands, see <see cref="Footing"/>. 0 if it has none.</summary>
        public int Number { get; init; }
        public bool On(int mode) => Modes.Length == 0 || Modes.Contains(mode);
    }

    public sealed record Someone(int Tid, float[] At)
    {
        public int[] Modes { get; init; } = [];
        public string Name { get; init; } = "";
        /// <summary>He is not there for everybody: a quest brings him, or a trial.</summary>
        public bool Apart { get; init; }
        public double[]? Size { get; init; }
        /// <summary>How he stands, see <see cref="Original.Actor.Pose"/>.</summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public int Pose { get; init; }
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? Idle { get; init; }
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? Habit { get; init; }
        /// <summary>The time he is there, if it is not always.</summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string[]? Time { get; init; }
        /// <summary>He only belongs to the life of the place, see <see cref="Bystanders"/>. Then his look is among those of the file.</summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public bool Everyday { get; init; }
        /// <summary>One of many: a soldier, a child, somebody in the street. Nobody of the story.</summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public bool Plain { get; init; }
        /// <summary>For those among them who walk, as with a <see cref="Fellow"/>: the way, the group and the place in it, or how far they stroll.</summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public int Way { get; init; }
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public int Band { get; init; }
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public int[]? Aside { get; init; }
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public int Wander { get; init; }
        public bool On(int mode) => Modes.Length == 0 || Modes.Contains(mode);
    }
    /// <summary>
    /// One line in the window of a dungeon. Worth: whom it counts, and for how many points each. Needed: so many fill it. Weight: its part of the whole. Bar: the line for the ordinary enemies, in which the bosses count
    /// as well, and a strong enemy for several weak ones. Chest: where the one stands that comes when it is full.
    /// </summary>
    public sealed record Line(int Needed, int Weight, bool Bar)
    {
        public SortedDictionary<int, int> Worth { get; init; } = [];
        public float[]? Chest { get; init; }
    }
    /// <summary>A map. Arrive: where one comes in. Areas: the places its programs know by name. Fights: the one each boss fights in.</summary>
    public sealed record Plan(Fellow[] Crew, float[]? Arrive)
    {
        /// <summary>Where its bosses stand, also those who only come later.</summary>
        public SortedDictionary<int, float[]> Bosses { get; init; } = [];
        /// <summary>What its window counts, by difficulty. The secret encounter of one has the number of the difficulty and a 1.</summary>
        public SortedDictionary<int, Line[]> Lines { get; init; } = [];
        public Someone[] Folk { get; init; } = [];
        /// <summary>Pieces of the map itself that the original puts up as figures, because they can move: the lid over a pit, a floor, a whole ship. Without them one falls. In the dungeons of this version only those a floor belongs to.</summary>
        public Piece[] Pieces { get; init; } = [];
        /// <summary>What the scripts call somebody who stands there from the beginning, only for dungeons: the programs of the skills look for these names.</summary>
        public SortedDictionary<string, int> Names { get; init; } = [];
        /// <summary>The floor of somebody who is no thing and can be fought, by his name. A program makes it firm while he lies there.</summary>
        public SortedDictionary<string, int> Numbers { get; init; } = new(StringComparer.Ordinal);
        public SortedDictionary<int, Dungeons.Round> Ways { get; init; } = [];
        public SortedDictionary<string, Place> Areas { get; init; } = new(StringComparer.Ordinal);
        public SortedDictionary<int, string> Fights { get; init; } = [];
        public Place? PlaceOf(int boss) => Fights.TryGetValue(boss, out var name) ? Areas.GetValueOrDefault(name) : null;
    }
    /// <summary>
    /// How somebody fights. Basic is his usual attack, 0 without one and <see cref="Renewed"/> if this version does not know it. Near: from how far he uses it. Idle: he only stands there. Sight, Angle: how far and how wide he looks ahead, 0 if he only fights back. Around: how close he notices
    /// somebody from every side. Far: how far he follows, below 0 without end, 0 if that is not said. Of several skills that are ready the first one comes.
    /// </summary>
    public sealed record Habit(int Basic, int Near, Use[] Skills)
    {
        public bool Idle { get; init; }
        public int Sight { get; init; }
        public int Angle { get; init; }
        public int Around { get; init; }
        public int Far { get; init; }
    }
    /// <summary>The later version gave him another usual attack. Then he keeps the one that is known of him here.</summary>
    public const int Renewed = -1;
    /// <summary>
    /// A skill of his. Whom: the word of the table for the target. From, To: how far away the target may be. First and Rest: milliseconds from the beginning of the fight, and until it comes again. Chance: of a hundred tries.
    /// Over, Below: only between these shares of his health, in percent. Own, Theirs: buffs he or the target has to have, below 0 must not have.
    /// </summary>
    public sealed record Use(int Skill, string Whom, int From, int To, int First, int Rest, int Chance)
    {
        /// <summary>The number of its place in the table, chains name it.</summary>
        public int Place { get; init; }
        public int Over { get; init; }
        public int Below { get; init; } = 100;
        public int[] Own { get; init; } = [];
        public int[] Theirs { get; init; } = [];
        /// <summary>What may follow right after it: the place of the other skill, how many milliseconds after this one has begun, and the chance that takes the place of its own.</summary>
        public int[][] Then { get; init; } = [];
        /// <summary>The server of the original asked a program whether it may be used. Nobody has that, so these are left to the files of the fights.</summary>
        public bool Asks { get; init; }
    }
    public sealed record File(SortedDictionary<int, Plan> Maps, SortedDictionary<int, Dictionary<string, JsonElement>> Looks, SortedDictionary<long, Habit> Habits)
    {
        /// <summary>Between which two numbers somebody is larger or smaller than his model, for those who are.</summary>
        public SortedDictionary<int, double[]> Sizes { get; init; } = [];
        /// <summary>How each boss was planned, by difficulty and number like the habits, and the curves over the number of players these name.</summary>
        public SortedDictionary<long, Measures.Measure> Measures { get; init; } = [];
        public Measures.Crowd[] Crowds { get; init; } = [];
        /// <summary>What the shops of the western version asked, by the number of the shop.</summary>
        public SortedDictionary<int, Offer[]> Offers { get; init; } = [];
        /// <summary>How somebody works on a thing of a map, and the things from the bag that are used for a quest. See Quests.Errands.cs.</summary>
        public SortedDictionary<int, Bar> Bars { get; init; } = [];
        public SortedDictionary<int, Tool> Tools { get; init; } = [];
        /// <summary>What every quest gives, and every dungeon that is done, by ten times its map and the difficulty.</summary>
        public SortedDictionary<int, Pay> Pays { get; init; } = [];
        public SortedDictionary<int, Pay> Runs { get; init; } = [];
        /// <summary>The portals between the maps of the open world, by the map they stand on.</summary>
        public SortedDictionary<int, Gate[]> Gates { get; init; } = [];
        /// <summary>The first and the last day of every festival, year after year.</summary>
        public SortedDictionary<string, string[][]> Calendar { get; init; } = [];
    }

    /// <summary>A portal. Map: where it leads. Arrive: where one comes out.</summary>
    public sealed record Gate(int Tid, float[] At, int Map, float[] Arrive);

    /// <summary>A reward, without experience: China has rebuilt the levels since. Choice: of these one takes a single one. Renown: a faction below 0 is that of the own class.</summary>
    public sealed record Pay(long Money)
    {
        public Good[] Goods { get; init; } = [];
        public Good[] Choice { get; init; } = [];
        public Reputations.Gain[] Renown { get; init; } = [];
    }
    /// <summary>Vocation: only for this class, -1 for everybody.</summary>
    public sealed record Good(int Tid, int Count, int Vocation = -1)
    {
        public bool IsFor(int vocation) => Vocation < 0 || Vocation == vocation;
    }

    /// <summary>Something that takes a while: the milliseconds, the words on the bar as the client translates them, empty if it cannot, and the row of sing_actions the figure moves by, 0 for none.</summary>
    public sealed record Bar(int Time, string Text, int Move)
    {
        [JsonIgnore] public object Words => Text.Length > 0 ? new LText(Text) : "Working";
    }
    /// <summary>A thing from the bag. Spent: how many of it are gone afterwards. Map and Area: where it has to be, 0 and empty for anywhere. Whom: who has to be near, any of them will do.</summary>
    public sealed record Tool(Bar Bar, int Spent)
    {
        public int Map { get; init; }
        public string Area { get; init; } = "";
        public int[] Whom { get; init; } = [];
    }

    /// <summary>
    /// What a shop asks for one thing: money and up to three currencies, all of them at once, each with its number. Money below 0: the client's own price. Needs: ways to be allowed, of which one is enough, each with
    /// the level of every faction in it, as the client counts them. Guild: the level it has to have.
    /// </summary>
    public sealed record Offer(int Tid, long Money)
    {
        /// <summary>It was for sale in the western version. Otherwise this is only the price of something that the client itself says a merchant has.</summary>
        public bool Sold { get; init; }
        public int[][] Coins { get; init; } = [];
        public int[][][] Needs { get; init; } = [];
        public int Guild { get; init; }
        public Limit? Limit { get; init; }
    }
    /// <summary>So many of it in every span of milliseconds, counted from one moment on. Shared: for all characters of an account together. Id: several things can have one limit together.</summary>
    public sealed record Limit(int Id, int Most, long Every, long Since, bool Shared);

    static readonly Lazy<File?> Read = new(() => Content.Bytes(FileName) is null ? null : Content.Load<File>(FileName));
    /// <summary>Other tables for a part of the self-test. Null inside of it: as if there were none.</summary>
    static readonly Setting<(bool Set, File? File)> Own = new((false, null));
    static File? Data => Own.Now is (true, var own) ? own : Read.Value;
    internal static void ForTest(File? data) => Own.Now = (true, data);
    internal static void AfterTest() => Own.Now = (false, null);

    public static bool IsThere => Data is not null;
    public static IReadOnlyDictionary<int, Plan> Maps => Data?.Maps ?? [];
    public static Plan? Of(int map) => Data?.Maps.GetValueOrDefault(map);
    public static Dictionary<string, JsonElement>? LookOf(int tid) => Data?.Looks.GetValueOrDefault(tid);
    public static double[]? SizeOf(int tid) => Data?.Sizes.GetValueOrDefault(tid);
    public static IReadOnlyDictionary<int, Offer[]> Offers => Data?.Offers ?? [];
    public static Offer? OfferOf(int shop, int tid) => Data?.Offers.GetValueOrDefault(shop)?.FirstOrDefault(o => o.Tid == tid);
    public static Bar? BarOf(int tid) => Data?.Bars.GetValueOrDefault(tid);
    public static Tool? ToolOf(int tid) => Data?.Tools.GetValueOrDefault(tid);
    /// <summary>Null: nobody knows, or the owner of the server does not want it.</summary>
    public static Pay? PayOf(int quest) => Config.Now.Quests.Rewards ? Data?.Pays.GetValueOrDefault(quest) : null;
    public static Pay? RunOf(int map, int mode) => Config.Now.Quests.Rewards ? Data?.Runs.GetValueOrDefault(map * 10 + mode) : null;
    public static string[][] CalendarOf(string festival) => Data?.Calendar.GetValueOrDefault(festival) ?? [];
    public static Gate[] GatesOn(int map) => Data?.Gates.GetValueOrDefault(map) ?? [];
    public static bool Pays => Config.Now.Quests.Rewards && Data?.Pays.Count > 0;
    public static (Measures.Measure Own, Measures.Crowd Curves)? MeasureOf(int tid, int mode) =>
        Data is { } d && d.Measures.TryGetValue(((long)mode << 32) + tid, out var own) && own.Crowd >= 0 && own.Crowd < d.Crowds.Length ? (own, d.Crowds[own.Crowd]) : null;
    /// <summary>A difficulty without a line of its own has that of the one before it, as the table says itself.</summary>
    public static Habit? HabitOf(int tid, int mode)
    {
        if (Data?.Habits is not { } all) return null;
        for (int m = Math.Clamp(mode, 0, 9); m >= 0; m--) if (all.TryGetValue(((long)m << 32) + tid, out var habit)) return habit;
        return null;
    }

    /// <summary>
    /// Somebody whose place was only guessed goes to where he stood, to the closest of his places if there were several. What the installed client says itself counts more: the second one is of a later version, in which
    /// some have moved. There only the exact spot is taken, if it is the same place.
    /// </summary>
    public static Quests.Npc Moved(int map, Quests.Npc n)
    {
        if (Of(map)?.Folk.Where(f => f.Tid == n.Tid).OrderBy(f => f.Apart).ThenBy(Way).FirstOrDefault() is not { } known || n.From != "guess" && Way(known) > SamePlace) return n;
        n = n with { Pose = known.Pose, Idle = known.Idle ?? "", Habit = known.Habit ?? "" };
        if (n.From != "guess" && Way(known) < SameSpot) return n;
        return n with { X = known.At[0], Y = known.At[1], Z = known.At[2], Face = known.At[3], From = Here, Stretch = known.Size };
        double Way(Someone f) => Math.Sqrt(Math.Pow(f.At[0] - n.X, 2) + Math.Pow(f.At[1] - n.Y, 2));
    }
    /// <summary>Many of the original took turns in one place, each for a quest of his. Here they are all there, so they step beside each other.</summary>
    /// <param name="inTurns">Whether only one of the two is ever shown.</param>
    public static Quests.Npc[] SideBySide(Quests.Npc[] people, Func<Quests.Npc, Quests.Npc, bool> inTurns)
    {
        const double Room = 110, Step = 140;
        var stand = new List<Quests.Npc>();
        foreach (var n in people)
        {
            bool Free(double x, double y) => !stand.Exists(o => !o.Loose && Math.Abs(o.X - x) < Room && Math.Abs(o.Y - y) < Room && Math.Abs(o.Z - n.Z) < Room && !inTurns(o, n)
                && Math.Pow(o.X - x, 2) + Math.Pow(o.Y - y, 2) < Room * Room);
            var at = n;
            for (int i = 0; n.From == Here && i < 24 && !Free(at.X, at.Y); i++)
                at = n with { X = n.X + (float)(Step * (1 + i / 8) * Math.Cos(i * Math.PI / 4)), Y = n.Y + (float)(Step * (1 + i / 8) * Math.Sin(i * Math.PI / 4)) };
            stand.Add(at);
        }
        return [.. stand];
    }
    const double SamePlace = 1500, SameSpot = 30;
    public const string Here = "original";

    /// <summary>What a dungeon counts at a difficulty. Null if nobody knows, or if the lines are not those of its bosses.</summary>
    public static Line[]? LinesOf(int map, int mode, Dungeons.Stop[] stops) => Of(map)?.Lines.GetValueOrDefault(mode) is { } lines && lines.Where(l => !l.Bar).ToArray() is var bosses
        && bosses.Length == stops.Length && stops.Index().All(s => s.Item.Bosses.Any(b => bosses[s.Index].Worth.ContainsKey(b.Tid))) ? lines : null;
    /// <summary>Where the chest of a boss stands.</summary>
    public static float[]? ChestOf(int map, int boss) => Of(map)?.Lines.Values.SelectMany(l => l).FirstOrDefault(l => !l.Bar && l.Chest is not null && l.Worth.ContainsKey(boss))?.Chest;
    /// <summary>Where the one for the whole dungeon stands.</summary>
    public static float[]? LastChestOf(int map, int mode) => Of(map)?.Lines.GetValueOrDefault(mode)?.FirstOrDefault(l => l.Bar)?.Chest;

    /// <summary>The patrols of one copy of a map: gives everybody his way, those of a group the same number.</summary>
    /// <param name="number">A number no other group has.</param>
    /// <param name="alarm">The patrols of this kind call each other.</param>
    public static Func<Fellow, Dungeons.Patrol?> Patrols(Plan plan, Func<long> number, Func<Fellow, int> alarm)
    {
        var bands = new Dictionary<int, long>();
        return f => plan.Ways.GetValueOrDefault(f.Way) is not { } way ? null : new(alarm(f) is > 0 and var call ? way with { Alarm = call } : way,
            f.Band == 0 ? number() : bands.TryGetValue(f.Band, out long known) ? known : bands[f.Band] = number(), f.Aside.ElementAtOrDefault(0), f.Aside.ElementAtOrDefault(1)) { Turns = f.Aside.Length == 2 };
    }

    /// <summary>The ordinary enemies of a dungeon at a difficulty, null if nobody knows them.</summary>
    public static Fellow[]? CrewOf(int map, int mode) => Of(map) is { Crew.Length: > 0 } plan ? [.. plan.Crew.Where(f => f.On(mode) && LookOf(f.Tid) is not null)] : null;
}
