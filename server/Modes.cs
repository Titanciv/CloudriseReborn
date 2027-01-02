using System.Text.Json;

namespace CloudriseReborn;

/// <summary>
/// The small games: races, snowball fights, hide and seek, one group against hordes, and those of our own. All of them go the same way: players sign up, a game is put together and gets a copy of its
/// map, everybody arrives, a countdown, the game itself, who was how good, a prize, the way back. Game.Modes.cs does all of that. What is special about one of them is a class derived from
/// <see cref="Play"/> in a file of its own (Play.*.cs). The client has a search for each of its games (arena_queue) and for most of them a board beside the map (<see cref="Board"/>).
/// </summary>
static class Modes
{
    public const string FileName = "modes.json";
    /// <summary>One search of the client: how many teams of how many players, on which maps, and from which level on.</summary>
    public sealed record Search(int Id, string Name, int[] Maps, int Teams, int Size, int Level);
    /// <summary>Figures: what the games put on their maps, by the number of its kind, with everything the client needs to show it.</summary>
    public sealed class Book
    {
        public Search[] Searches { get; init; } = [];
        public SortedDictionary<int, Dictionary<string, JsonElement>> Figures { get; init; } = [];
    }
    static readonly Lazy<Book> Loaded = new(() => Content.Load<Book>(FileName));
    public static Book Data => Loaded.Value;

    /// <summary>
    /// A game one can play. Word: what one types behind !play. Id: its search in the client, 0 for one that never was in the original. With one player in a team and several teams everybody is for himself,
    /// and friends who sign up together still come into the same game.
    /// </summary>
    public sealed record Mode(string Word, int Id, string Title, int[] Maps, int Teams, int Size, int Level, Func<Play> New)
    {
        public int Most => Teams * Size;
        public bool EachAlone => Size == 1 && Teams > 1;
        /// <summary>With fewer a game does not begin, whatever the host says.</summary>
        public int Least { get; init; } = 1;
        /// <summary>A group plays it for itself and waits for nobody.</summary>
        public bool OnItsOwn { get; init; }
        /// <summary>What else one can type behind its word, for the list of games. Answers: what such words ask about, null if they are no question.</summary>
        public string More { get; init; } = "";
        public Func<string[], Line[]?>? Answers { get; init; }
        /// <summary>Not part of the original, so the client has no search for it.</summary>
        public bool Own => Id == 0;
        /// <summary>The client has all of it, but the western version never let anybody in. Like the own ones it only exists where the host wants it.</summary>
        public bool Extra { get; init; }
    }

    /// <summary>A line of text with names of the client in it, which each client shows in its own language. {1} is the first of them. They stand there as the tables have them: L("...").</summary>
    public sealed record Line(string Text, params string[] Names)
    {
        /// <summary>The text the client puts together itself (share/locale: B fills in, L translates), or a plain one.</summary>
        public object ForClient(string before = "") => Names.Length == 0 ? before + Text : new LText($"B({Quoted(before + Text)},{string.Join(',', Names.Select(n => IsName(n) ? n : Quoted(n)))})");
        static bool IsName(string n) => n.Length > 5 && n.StartsWith("L(\"", StringComparison.Ordinal) && n.EndsWith("\")", StringComparison.Ordinal) && !n[3..^2].Contains('"') && !n.Contains('\\');
        static string Quoted(string t) => "\"" + t.Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"";
    }

    static readonly Lazy<Mode[]> Known = new(() => [.. Play.Games().Select(make => make()).OfType<Mode>()]);
    internal static Mode[]? MoreForTest;
    /// <summary>All games this content has maps for. Which of them are open is up to the host.</summary>
    public static IEnumerable<Mode> All => MoreForTest is null ? Known.Value : Known.Value.Concat(MoreForTest);
    public static IEnumerable<Mode> Open => All.Where(IsOpen);
    public static bool IsOpen(Mode m) => Rules.Enabled && (!m.Own && !m.Extra || Rules.OwnGames) && !Rules.Closed.Contains(m.Word, StringComparer.OrdinalIgnoreCase);
    public static Mode? Of(string word) => All.FirstOrDefault(m => m.Word.Equals(word, StringComparison.OrdinalIgnoreCase));
    public static Mode? Of(long search) => search <= 0 ? null : All.FirstOrDefault(m => m.Id == search);

    /// <summary>How somebody or something looks, null if the client does not know it.</summary>
    public static Dictionary<string, JsonElement>? LookOf(int tid) => Data.Figures.GetValueOrDefault(tid) ?? Origin.LookOf(tid);
    // Numbers of the things and of the enemies of the games, apart from everybody else's
    const long FirstThing = 1_700_000_000;
    const int PerGame = 5000;
    public const long FirstFoe = 1_690_000_000;
    public static long UidOf(int game, int thing) => FirstThing + (long)game % 40_000 * PerGame + thing % PerGame;

    /// <summary>
    /// One of the client's own: how many play it and where stands in its search. Alone: everybody is for himself, although the search calls them a team. Null if this content does not know the search or has
    /// no map for it that the game can use.
    /// </summary>
    public static Mode? FromClient(string word, int id, string title, Func<Play> make, int least = 1, bool alone = false)
    {
        if (Array.Find(Data.Searches, s => s.Id == id) is not { } s) return null;
        int[] maps = [.. s.Maps.Where(m => Travel.Maps.ContainsKey(m) && make().Fits(m))];
        return maps.Length == 0 ? null : new(word, id, title, maps, alone ? s.Teams * s.Size : s.Teams, alone ? 1 : s.Size, s.Level, make) { Least = least };
    }

    /// <summary>
    /// What the host may change. OwnGames: also those that never were in the western version, like the Boss-Rush and the snowball fight. Closed: words of games nobody can play. WaitSeconds: how long the last one who signed up waits for
    /// more before a game begins that is not full.
    /// </summary>
    public sealed record Settings
    {
        public bool Enabled { get; init; } = true;
        public bool OwnGames { get; init; }
        public string[] Closed { get; init; } = [];
        public int WaitSeconds { get; init; } = 30;
        public int CountdownSeconds { get; init; } = 10;
        public Rush.Settings Rush { get; init; } = new();
        /// <summary>Leaves of Joy for everybody who has done something in a game, and two thirds more for the best of several. Only where their merchant is open.</summary>
        public int Leaves { get; init; } = 15;
        /// <summary>What the host gives for a game, by its word, besides what it gives by itself.</summary>
        public IReadOnlyDictionary<string, Award[]> Prizes { get; init; } = Nothing;
        static readonly Dictionary<string, Award[]> Nothing = []; // one for all, so that two settings without prizes are equal
        public bool Sensible => Closed is not null && Prizes is not null && Leaves is >= 0 and <= 1000 && WaitSeconds is >= 0 and <= 600 && CountdownSeconds is >= 3 and <= 60 && Rush is { Minutes: >= 1 and <= 240, Level: >= 0 and <= 390, Harder: >= 0 and <= 50, Tokens: >= 0 and <= 1000 }
            && Prizes.Values.All(list => list is not null && list.All(a => a is { Place: >= 0, Points: >= 0, Item: > 0, Count: >= 1 and <= 9999 }));
    }
    /// <summary>Place: the last one that gets it, 0 for everybody. Points: so many at least, in the Boss-Rush the bosses.</summary>
    public sealed record Award
    {
        public int Place { get; init; }
        public double Points { get; init; }
        public int Item { get; init; }
        public int Count { get; init; } = 1;
    }
    public static IEnumerable<(int Tid, int Count)> PrizesOf(Mode mode, int place, double points) =>
        Rules.Prizes.Where(p => p.Key.Equals(mode.Word, StringComparison.OrdinalIgnoreCase)).SelectMany(p => p.Value).Where(a => (a.Place == 0 || place <= a.Place) && points >= a.Points).Select(a => (a.Item, a.Count));
    /// <summary>A later version gives 10 or 15 for a game and 15 or 25 to the winner, in a currency of its own. Here it is the one of the Leisureland merchant, as the western texts say.</summary>
    public static IEnumerable<(int Tid, int Count)> LeavesFor(int place, double points, int players) =>
        Rules.Leaves > 0 && points > 0 && Shops.HasLeisure ? [(OtherShops.Leaf, Rules.Leaves + (place == 1 && players > 1 ? Rules.Leaves * 2 / 3 : 0))] : [];
    internal static Settings? ForTest;
    public static Settings Rules => ForTest ?? Config.Now.Modes;

    /// <summary>
    /// The board of the client beside the map. Nothing but values of the map fill it (message 490): whether the game runs and until when, who plays, and how many points everybody has. Record: under which
    /// name the players stand. State and Points: the paths of both. Leaders: where the teams count and not the players, the record of the teams.
    /// </summary>
    public sealed record Board(string Record, string State, string Points, string? Leaders = null)
    {
        public string Started { get; init; } = "IsGameStarted";
        public string Over { get; init; } = "IsGameOver";
        public string Ends { get; init; } = "dwRemainingTimeMs";
        /// <summary>When everybody sees the countdown before the game, for the boards that have a value of its own for it.</summary>
        public string? Begins { get; init; }
        /// <summary>In the record of the players: which player stands for the team.</summary>
        public string Leader { get; init; } = "";

        // How the client names the values of a record (client/scene_manager)
        public static string PlayersOf(string record) => $"RD.{record}.players";
        public static string Property(string record, long pid, int property) => $"RD.{record}.pinfo.{pid}.prop.{property}";
        public static string Value(string record, long pid, string key) => $"RD.{record}.cehua.{pid}.{key}";
        public const int Name = 2;
    }

    /// <summary>The boards of the western client (addons/ActivityInfoBoard). It opens the one of a map by itself.</summary>
    public static readonly Board FlyRace = new("FlyRace", "FlyRace.GameState.", "FlyRace.Player.nDis"), Parkour = new("parkour", "Parkour.GameState.", "Parkour.Player.nScore"),
        Bombs = new("Bombman", "Bombman.GameState.", "Bombman.Player.nScore"), Cooking = new("CookPlus", "CookPlus.GameState.", "CookPlus.Player.nScore"),
        Snow = new("WinterPvp", "WinterPvp.GameState.", "WinterPvp.Player.nPlayerScore") { Started = "bIsGameStarted", Over = "bIsGameOver", Ends = "qwGameEndTime", Begins = "qwReadyStartTime" },
        Rowing = new("Rowing", "Rowing.GameState.", "Rowing.Player.nTotalPoint", "RowingLeader") { Leader = "Rowing.Player.qwLeaderUID" },
        Birds = new("FightingCock", "FightingCock.GameState.", "FightingCock.Player.nTotalPoint", "FightingCockLeader") { Leader = "FightingCock.Player.qwLeaderUID" },
        Pumpkins = new("Halloween", "Halloween.GameState.", "Halloween.Player.nTotalPoint", "HalloweenLeader") { Leader = "Halloween.Player.qwLeaderUID" };
}

/// <summary>
/// The rules of one small game. A new game is a class derived from this one and a line in <see cref="Games"/>, everything else is there already. The server calls all of it one after another, never two
/// things at a time, so nothing here needs a lock. What a game can do with its players and its map stands in <see cref="Game.Contest"/>, which is <see cref="Of"/>.
/// </summary>
abstract partial class Play
{
    internal Game.Contest Of = null!;

    public virtual Modes.Board? Board => null;
    /// <summary>After so many seconds it is over in any case.</summary>
    public virtual int Seconds => 300;
    /// <summary>How long everybody waits at the start, in seconds.</summary>
    public virtual int Countdown => Modes.Rules.CountdownSeconds;
    /// <summary>The teams can hurt each other with their usual skills.</summary>
    public virtual bool Fights => false;
    /// <summary>Somebody who has fallen stands at the start again after so many seconds. 0: he lies there until the end.</summary>
    public virtual int RisesAfter => 5;
    /// <summary>Whether the content knows what this game needs on a map of its search.</summary>
    public virtual bool Fits(int map) => true;
    /// <summary>What somebody has typed behind the word of the game. Returns what is wrong with it. Called before anything else.</summary>
    public virtual string? Chosen(string[] words) => null;
    /// <summary>A copy of a map the game puts together by itself. Null: an empty one of the map that was chosen.</summary>
    internal virtual Instance? Open() => null;
    /// <summary>Where a player begins. The place of his team, or his own.</summary>
    public abstract Place Start(Game.Contestant p);

    /// <summary>Everybody is there, the countdown begins. Here a game sets up what stands on its map.</summary>
    public virtual void Prepare() { }
    public virtual void Begin() { }
    /// <summary>Ten times a second while it runs.</summary>
    public virtual void Tick(long now) { }
    public virtual void Fell(Game.Contestant p, Game.Contestant? by) { }
    /// <summary>He stands at his start again. What he had from the game and lost with his life he gets here.</summary>
    public virtual void Risen(Game.Contestant p) { }
    /// <summary>An effect of another player, or one's own, has hit somebody. Which one it was is the number in the tables of the client.</summary>
    public virtual void Struck(Game.Contestant p, Game.Contestant? by, int effect) { }
    /// <summary>He uses a skill.</summary>
    public virtual void Used(Game.Contestant p, int skill) { }
    /// <summary>An enemy has been defeated. By: who has struck him last.</summary>
    public virtual void Slain(Enemy enemy, Game.Contestant? by) { }
    /// <summary>A player has clicked on something the game has put there.</summary>
    public virtual void Touched(Game.Contestant p, long thing) { }
    public virtual void Left(Game.Contestant p) { }
    /// <summary>Whether it is decided before the time is over.</summary>
    public virtual bool IsDecided => false;
    /// <summary>It is over, nobody has left yet. The order is fixed after this.</summary>
    public virtual void End() { }
    /// <summary>The best first. Usually whoever was first at the goal, then whoever has the most points.</summary>
    public virtual IEnumerable<Game.Contestant> Order() => Of.Players.Where(p => p.There).OrderBy(p => p.Gone).ThenBy(p => p.Done == 0 ? long.MaxValue : p.Done).ThenByDescending(p => p.Points);
    /// <summary>How good somebody was, for the list at the end.</summary>
    public virtual string Result(Game.Contestant p) => $"{p.Points:0} points";
    /// <summary>What somebody gets for his place. The first is 1.</summary>
    public virtual IEnumerable<(int Tid, int Count)> Prize(Game.Contestant p, int place) => [];

    /// <summary>All games there are. Each says what it is, or null if this content cannot show it.</summary>
    internal static IEnumerable<Func<Modes.Mode?>> Games() => [SkyRace.Mode, CloudRun.Mode, Horde.Mode, Snow.Small, Snow.Large, PumpkinHunt.Mode, BossRush.Mode];
    /// <summary>Figures of the client that games put up and that stand on none of their maps, for the export.</summary>
    internal static readonly int[] Figures = [Snow.Dummy];
    /// <summary>
    /// What games give a player that hangs on no bar of skills and is no buff with a bar, for the export of the programs (rows-games.bin). Those are in there anyway. At the banquet of the pumpkins: the shape of a
    /// spirit, what it stands, its flight and its sight, the arrows, the bright edge of a thing, and how somebody fades away.
    /// </summary>
    internal static readonly (string Kind, int Id)[] Programs = [.. new[] { 4478, 4501, 4511, 4522, 4545, 4549, 4570, 4571, 4594, 4645, 5175 }.Select(b => ("buff", b)), ("skill", 2632), ("skill", 2697), ("effect", 12640016)];
}
