namespace CloudriseReborn;

/// <summary>
/// The functions on the General page of the skill window (功能): group 401 of the client's table "collection". The client only says which one was pressed (85). What each of them did stood
/// in a script of the original server, which the table names. Two of these are in the client all the same: sitting down and another pose (scripts/emotionaction). The others follow the
/// texts of the table: what opens, for whom, and how long it rests. See docs/03-Systems/General-Page.md.
/// </summary>
static class General
{
    /// <summary>Another pose, sitting down to recover, the journey to any map, and the two talismans to the own home: one leads back once, the other as often as one likes.</summary>
    public const int Pose = 666, Sit = 1504, Journey = 2181, Home = 735, Mark = 1054;
    /// <summary>From talents of the guild: its chest comes to the members, and the members come to the caller.</summary>
    public const int Chest = 6518, Call = 6519;
    /// <summary>The level for sitting stands in the table. The one for the journey does not. The first window that tells the player to use it is the one for practice, and that begins here.</summary>
    public const int SitLevel = 40, JourneyLevel = 73;

    /// <summary>Sitting down and getting up again are skills of the client with a program each. The buff comes with the first, heals and ends with the first step.</summary>
    public const int SitDown = 1000003, GetUp = 1000004, Sitting = 1090020;
    public static readonly (string Kind, int Id)[] Programs = [("skill", SitDown), ("skill", GetUp), ("buff", Sitting)];

    /// <summary>The talisman of each class (vocation_templ, HearthStoneID) and the travel point of the place its text names.</summary>
    static readonly Dictionary<int, (int Id, int Station)> Talismans = new()
    {
        [0] = (1511, 73), [1] = (1512, 72), [2] = (1513, 76), [3] = (1514, 77), [4] = (1515, 79), [5] = (1516, 81), [6] = (1518, 173), [7] = (1519, 174), [9] = (1518, 173),
    };
    public static int TalismanOf(int vocation) => Talismans.GetValueOrDefault(vocation).Id;
    public static int SchoolOf(int vocation) => Talismans.GetValueOrDefault(vocation).Station;
    static readonly HashSet<int> All = [Pose, Sit, Journey, Home, Mark, Chest, Call, .. Talismans.Values.Select(t => t.Id)];
    public static bool Knows(long id) => id is > 0 and <= int.MaxValue && All.Contains((int)id);

    const int Minute = 60_000;
    /// <summary>How long one rests, by its text. Faster: the guild has the talent for it, see <see cref="GuildRules.FasterTalismans"/>.</summary>
    public static int RestOf(int id, bool faster) => id switch
    {
        Sit => 500,
        Pose => 5000,
        Journey => (faster ? 60 : 90) * Minute,
        Mark => 5 * Minute,
        Chest => 60 * Minute,
        Call => 180 * Minute,
        _ => (faster ? 7 : 10) * Minute,
    };

    /// <summary>
    /// Of the stamp for standing the client takes the rest by the number of its poses, and begins the pose at that moment (modules/asm/action_sync). So the next stamp is the
    /// latest moment that gives the pose after this one.
    /// </summary>
    public const int Poses = 6;
    public static long PoseAfter(long stamp, long now) => now - ((now - stamp - 1) % Poses + Poses) % Poses;

    /// <summary>Some maps of the world have buttons of their own below the name. This is the word the client sends with them, and the travel point they mean, as far as it has one.</summary>
    static readonly Dictionary<string, string> Spots = new()
    {
        ["LanTaoShuiJia"] = "澜涛水家", ["XianYouJi"] = "仙游集", ["TongZuoTai"] = "同坐台", ["JiuLongTan"] = "九龙潭", ["HuanHuaZhou"] = "浣花洲",
    };

    /// <summary>Maps in the open with a travel point.</summary>
    public static bool Reaches(int map) => Travel.Maps.GetValueOrDefault(map) is { Type: 0, Station: not 0 } m && Travel.Stations.ContainsKey(m.Station) && !Secluded.Is(map) && !Travel.IsPlayground(map);

    /// <summary>Where the journey to a map ends, null if it cannot be reached.</summary>
    public static Travel.Station? GoalOf(int map, string? spot) => !Reaches(map) ? null
        : spot is not null && Spots.TryGetValue(spot, out var name) && Travel.Stations.Where(s => s.Value.Map == map && Travel.SpotOf(s.Key)[0] == name).Select(s => s.Value).FirstOrDefault() is { } own ? own
        : Travel.Stations[Travel.Maps[map].Station];

    /// <summary>The world map only lets the player click a map after this word about it. All of them are open here, as all travel points are.</summary>
    public static LuaTable OpenMaps()
    {
        var t = new LuaTable();
        foreach (int map in Travel.Maps.Keys.Where(Reaches).Order()) t.Set($"\0\0MapTranspot.{map}.IsOpen", true);
        foreach (string spot in new[] { "17_JiuLongTan", "15_HuanHuaZhou" }) t.Set($"\0\0MapTranspot.{spot}.IsOpen", true);
        return t;
    }

    // What has been called, and the way back, which everybody only sees for themselves
    const long FirstUid = 9_100_000, LastUid = 9_199_998;
    public const long BackUid = LastUid + 1;
    public static bool IsCalled(long uid) => uid is >= FirstUid and <= BackUid;
    public static long UidOf(long number) => FirstUid + number % (LastUid - FirstUid + 1);
}
