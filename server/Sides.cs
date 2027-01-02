namespace CloudriseReborn;

/// <summary>
/// The two sides players can fight for in the open world, the red one (天玄教) and the blue one (神一道天). Nobody has to choose one, and nobody can be hit who has not switched the
/// fight on himself. The windows are addons/CampChange, addons/CampGuide and addons/PlayerBrief of the client, who is whose enemy stands in its game/actor_proxy.c.
/// </summary>
static class Sides
{
    public const int None = 0, Red = 1, Blue = 2;
    /// <summary>Properties: the side of somebody (prop_base_camp_choice), whether he fights for it at the moment (prop_sys_pvp_switch), and that he may at all (prop_switch_pvp_limit).</summary>
    public const int Choice = 35, Fights = 180, MayFight = 328;
    /// <summary>The skill that switches the fight on and off. Its program does all of it, down to the rest until six in the morning. The buttons for it are on the General page of the skill window.</summary>
    public const int Switch = 1000152;
    public static readonly int[] Buttons = [921, 1064];
    /// <summary>What the windows call on the server.</summary>
    public const string Script = "scripts/camp/campchange.lua", Window = "CampChange";
    const string Key = "side";
    /// <summary>The name of property 35. Under it the side is saved a second time, for the lists that show somebody who is away.</summary>
    public const string Actor = "prop_base_camp_choice";

    /// <summary>What the host may change. Level: from which on somebody can choose, a guess. Peaceful: maps of the open world where nobody can be hit, Cloudrise is our own choice.</summary>
    public sealed record Settings
    {
        public bool Enabled { get; init; } = true;
        public int Level { get; init; } = 37;
        public int[] Peaceful { get; init; } = Usual;
        static readonly int[] Usual = [14]; // the same one each time, two settings with the default are equal
        /// <summary>The client says that one can only leave in the next week.</summary>
        public bool StayTheWeek { get; init; } = true;
        /// <summary>How many days a guild waits before it can choose a side again, or give one up again. The client says 60.</summary>
        public int GuildDays { get; init; } = 60;
    }
    internal static Settings? ForTest;
    public static Settings Rules => ForTest ?? Config.Now.Sides;

    /// <summary>Saved with the settings of a character: the side, and in which week it was chosen or left.</summary>
    public static (int Side, long Week) Of(LuaTable? preferences) => preferences?[Key] is LuaTable t && t["side"] is long and >= None and <= Blue and var side ? ((int)side, t["week"] as long? ?? 0) : (None, 0);
    public static LuaTable With(LuaTable? preferences, int side, long week) => PlayerPreferences.With(preferences, Key, new LuaTable().Set("side", (long)side).Set("week", week));

    /// <summary>Whether two sides are the two that fight each other.</summary>
    public static bool Apart(int one, int other) => one != None && other != None && one != other;

    /// <summary>
    /// How many of the other side somebody has helped to defeat, kept with the side. Weekly counts wherever that is possible, Daily only in the hours and on the maps of the event, as the page for
    /// fights between players in the window of the character says. What it gave for that in the original is described there too, but not built.
    /// </summary>
    public static (long Daily, long Weekly) Victories(LuaTable? preferences, long day, long week) => preferences?[Key] is not LuaTable t ? (0, 0)
        : (t["day"] as long? == day ? Math.Max(0, t["daily"] as long? ?? 0) : 0, t["fought"] as long? == week ? Math.Max(0, t["weekly"] as long? ?? 0) : 0);
    public static LuaTable WithVictory(LuaTable? preferences, long day, long week, bool ofEvent)
    {
        var ((side, chosen), (daily, weekly)) = (Of(preferences), Victories(preferences, day, week));
        return PlayerPreferences.With(preferences, Key, new LuaTable().Set("side", (long)side).Set("week", chosen).Set("day", day).Set("daily", daily + (ofEvent ? 1 : 0)).Set("fought", week).Set("weekly", weekly + 1));
    }

    /// <summary>The hours in which the event of the two sides took place, and its maps, from modules/pvpweekaward: Tuesday and Friday evening, the weekend from one o'clock on.</summary>
    static readonly int[] EventMaps = [21, 33, 2508, 2534];
    public static bool IsEvent(DateTime now, int map) => EventMaps.Contains(map) && (now.DayOfWeek switch
    {
        DayOfWeek.Tuesday or DayOfWeek.Friday => (new TimeSpan(19, 30, 0), new TimeSpan(21, 30, 0)),
        DayOfWeek.Saturday or DayOfWeek.Sunday => (new(13, 0, 0), new(23, 0, 0)),
        _ => (TimeSpan.MaxValue, TimeSpan.MinValue),
    }) is var (from, to) && now.TimeOfDay >= from && now.TimeOfDay <= to;

    /// <summary>The values of that page, named after the side that lost: week and day.</summary>
    public static (string Weekly, string Daily) Counters(int side) => side == Red ? ("\0\0PVPSelf.SYDTWeekKill", "\0\0PVPSelf.SYDTDailyKillJMG") : ("\0\0PVPSelf.TXJWeekKill", "\0\0PVPSelf.TXJDailyKillJMG");

    /// <summary>Whether players may fight on this map at all: the open world without the maps the host has taken out, never inside a copy or at home.</summary>
    public static bool IsOpen(Place at) => at.Copy?.Match is not null || at.Copy?.Contest is { Play.Fights: true } || Rules.Enabled && at.Copy is null && at.Map != HomeRules.Map && !Dungeons.All.ContainsKey(at.Map) && !Rules.Peaceful.Contains(at.Map);

    /// <summary>What two players on an open map are to each other, as the client works it out: -1 enemies, 0 nothing, 1 friends. Whoever does not fight is a friend of all others who do not.</summary>
    public static int Relation(int side, bool fights, int other, bool theyFight) =>
        !fights || !theyFight ? fights == theyFight ? 1 : 0 : side == other ? 1 : side == None || other == None ? 0 : -1;

    /// <summary>The side with fewer players is the one the window recommends. With as many on both chance decides.</summary>
    public static int Smaller(int red, int blue) => red == blue ? Random.Shared.Next(Red, Blue + 1) : red < blue ? Red : Blue;

    /// <summary>The words of the client for how many play for a side, compared with the other one, and whether somebody can join. Here everybody always can.</summary>
    public static (string Many, string May) Crowded(int here, int there) =>
        (here + there < 5 || Math.Abs(here - there) <= (here + there) / 10 ? "人数均衡" : here < there ? "人数较少" : "人数较多", "可任意加入");

    public static string NameOf(int side) => side switch { Red => "天玄教", Blue => "神一道天", _ => "秦陵之盟" };
    /// <summary>For the chat of this server.</summary>
    public static string Plain(int side) => side switch { Red => "the red side", Blue => "the blue side", _ => "no side" };
}
