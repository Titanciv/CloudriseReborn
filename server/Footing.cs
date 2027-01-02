namespace CloudriseReborn;

/// <summary>
/// Which floors and walls of a map are firm. In the heights of a map (<see cref="HeightMap"/>) every floor carries a number. 1 is the ground and 2 the water, those are always there. Any other one is only firm for a client
/// while the server says so (<see cref="World.Footing"/>): the bridge that appears in the middle of a fight, the tiles a boss tears away, the wall around a game. Nobody says it, and everybody falls through the bridge.
/// The scripts of the maps said it, and only the original server had those. What is known here comes from three places: the figures a number belongs to in the tables of the original server
/// (<see cref="Origin.Piece.Number"/>), the programs of skills and buffs, which switch numbers themselves, and the heights, in which a thin floor with nothing under it can only be something to walk on.
/// </summary>
static class Footing
{
    public const int Ground = 1, Water = 2, Most = 1024;
    public static bool IsSwitched(int number) => number is > Water and <= Most;

    /// <summary>Firm from the beginning, and parts of the map the client hides until somebody shows them.</summary>
    public sealed record Opening(int[] Firm) { public string[] Shown { get; init; } = []; }

    /// <summary>
    /// Yinming Spring: 107 is the bridge of light from the arrival down to the first boss. 101 to 106 come from the arena to the islands around it, his programs (3333820, 3333844) light them one after another. 115, 116 and 117 are the three
    /// parts of the last floor, which break away in that fight (2552, 2324, 2553), and 120 leads there.
    /// </summary>
    static readonly Dictionary<int, Opening> Known = new()
    {
        [1071] = new([107, 115, 116, 117, 120]) { Shown = ["BossBridge07"] },
        [1072] = new([107, 115, 116, 117, 120]) { Shown = ["BossBridge07"] },
    };
    /// <summary>Numbers a program switches on. Until then they are not there, whatever they look like in the heights.</summary>
    static readonly Dictionary<int, int[]> Awaited = new() { [1071] = [101, 102, 103, 104, 105, 106], [1072] = [101, 102, 103, 104, 105, 106] };

    /// <summary>What the heights of a map hold of one number. Box: from and to in x, y and z. Tiles: how many squares of 400 units. Thin: the part of it that is no thicker than a plate. Free: the part with no ground below it.</summary>
    public sealed record Span(int[] Box, int Tiles, double Thin, double Free)
    {
        /// <summary>Something to walk on, not a wall: nearly all of it is a plate, and whoever goes through it falls.</summary>
        public bool Carries => Thin >= 0.9 && Free >= 0.5;
    }
    public const string FileName = "footing.json";
    static readonly Lazy<Dictionary<int, SortedDictionary<int, Span>>> Spans = new(() =>
    {
        return Content.Bytes(FileName) is null ? [] : Content.Load<Dictionary<int, SortedDictionary<int, Span>>>(FileName);
    });

    /// <summary>What is firm on a map from the beginning.</summary>
    public static SortedSet<int> At(int map)
    {
        SortedSet<int> firm = [.. Known.GetValueOrDefault(map)?.Firm ?? []];
        int[] later = Awaited.GetValueOrDefault(map) ?? [];
        foreach (var (number, span) in Spans.Value.GetValueOrDefault(map) ?? []) if (span.Carries && IsSwitched(number) && !later.Contains(number)) firm.Add(number);
        if (Dungeons.All.ContainsKey(map)) foreach (var piece in Origin.Of(map)?.Pieces ?? []) if (IsSwitched(piece.Number)) firm.Add(piece.Number); // elsewhere nobody puts them up
        return firm;
    }

    /// <summary>"door_boss_3": the boss a door leads to, counted from 1. 0 for anything else.</summary>
    public static int DoorTo(string name) => name.StartsWith("door_boss_", StringComparison.Ordinal) && int.TryParse(name["door_boss_".Length..], out int boss) ? boss : 0;
    public static string[] ShownAt(int map) => Known.GetValueOrDefault(map)?.Shown ?? [];
}

sealed partial class Fight
{
    /// <summary>The floors of one map or copy. Before: how they were when the fight of a boss changed them, by his uid.</summary>
    sealed class Floors(SortedSet<int> firm)
    {
        public SortedSet<int> Firm = firm;
        public Dictionary<string, bool> Zones = new(StringComparer.Ordinal);
        public readonly Dictionary<long, (SortedSet<int> Firm, Dictionary<string, bool> Zones)> Before = [];
    }
    readonly Dictionary<int, Floors> _floors = [];
    readonly Dictionary<long, (HashSet<int> More, HashSet<int> Less)> _footing = []; // what is different for one player alone
    readonly HashSet<long> _switchedFor = []; // whose client knows of more than the ground and the water

    Floors FloorsOf(int map, int scene)
    {
        if (_floors.TryGetValue(scene, out var floors)) return floors;
        floors = new(Footing.At(map));
        foreach (string zone in Footing.ShownAt(map)) floors.Zones[zone] = true;
        return _floors[scene] = floors;
    }

    /// <summary>Somebody has come to a map: what is firm here, and which hidden parts of it can be seen. What was different for him alone is over, his client has forgotten it as well.</summary>
    public void Ground(long pid, bool arriving)
    {
        lock (_lock)
        {
            if (arriving) _footing.Remove(pid);
            if (where(pid) is not { } at) return;
            var floors = FloorsOf(at.Map, at.Scene);
            // Most maps only have the ground and the water, and there a client needs to hear nothing
            if (_switchedFor.Contains(pid) || _footing.ContainsKey(pid) || floors.Firm.Any(Footing.IsSwitched)) TellFloors(pid, floors);
            if (arriving && floors.Zones.Count > 0) ShowZones(pid, floors.Zones);
        }
    }

    /// <summary>What is firm for a player right now.</summary>
    internal SortedSet<int> FirmFor(long pid)
    {
        lock (_lock)
        {
            if (where(pid) is not { } at) return [];
            SortedSet<int> firm = [.. FloorsOf(at.Map, at.Scene).Firm];
            if (_footing.TryGetValue(pid, out var own)) { firm.UnionWith(own.More); firm.ExceptWith(own.Less); }
            return firm;
        }
    }

    void TellFloors(long pid, Floors floors)
    {
        IEnumerable<int> firm = floors.Firm;
        if (_footing.TryGetValue(pid, out var own)) firm = firm.Union(own.More).Except(own.Less);
        int[] now = [.. firm];
        if (now.Any(Footing.IsSwitched)) _switchedFor.Add(pid); else _switchedFor.Remove(pid);
        frameToPlayer(pid, World.AllFloors, World.Footing(now));
    }

    void ShowZones(long pid, IEnumerable<KeyValuePair<string, bool>> zones)
    {
        var table = new LuaTable();
        foreach (var (name, seen) in zones) table.Set(name, seen);
        frameToPlayer(pid, World.ScriptFrame, Pickle.Pack(World.InvokeClient, "DesignFunction", "SetSceneZoneListVisible", table));
    }

    /// <summary>A program makes a floor firm for everybody, or takes it away.</summary>
    internal void SetFloor(int map, int scene, int number, bool firm)
    {
        if (!Footing.IsSwitched(number)) return;
        lock (_lock)
        {
            var floors = FloorsOf(map, scene);
            if (floors.Firm.Contains(number) == firm) return;
            Keep(floors, scene);
            if (firm) floors.Firm.Add(number); else floors.Firm.Remove(number);
            foreach (long pid in PlayersOn(scene)) TellFloors(pid, floors);
        }
    }

    /// <summary>
    /// For one player alone. The programs say it the other way round: SetSpanMask on a player takes the floor away from him, UnSetSpanMask gives it back. The walls of a small game are only there for whoever plays it.
    /// </summary>
    internal void SetFloorFor(long pid, int number, bool firm)
    {
        if (!Footing.IsSwitched(number) || where(pid) is not { } at) return;
        lock (_lock)
        {
            var floors = FloorsOf(at.Map, at.Scene);
            if (!_footing.TryGetValue(pid, out var own)) _footing[pid] = own = ([], []);
            bool news = firm ? own.Less.Remove(number) | (!floors.Firm.Contains(number) && own.More.Add(number)) : own.More.Remove(number) | own.Less.Add(number);
            if (news) TellFloors(pid, floors);
        }
    }

    /// <summary>A program shows a player a hidden part of the map, or hides one. Whoever comes later sees the same.</summary>
    internal void ShowZone(long pid, string name, bool seen)
    {
        if (name.Length is 0 or > 60 || where(pid) is not { } at) return;
        lock (_lock)
        {
            var floors = FloorsOf(at.Map, at.Scene);
            if (!floors.Zones.TryGetValue(name, out bool now) || now != seen) { Keep(floors, at.Scene); floors.Zones[name] = seen; }
            ShowZones(pid, [new(name, seen)]);
        }
    }

    void Keep(Floors floors, int scene)
    {
        foreach (var boss in _enemies.Values.Where(e => e.Scene == scene && e.Npc.Boss && !e.Dead && e.Attackers.Count > 0)) floors.Before.TryAdd(boss.Npc.Uid, ([.. floors.Firm], new(floors.Zones, StringComparer.Ordinal)));
    }

    /// <summary>The boss has gone home: his map is as it was before the fight. If he has fallen it stays as it is, the way on may lead over it.</summary>
    void Mend(Enemy boss)
    {
        if (!_floors.TryGetValue(boss.Scene, out var floors) || !floors.Before.Remove(boss.Npc.Uid, out var before)) return;
        var players = PlayersOn(boss.Scene);
        foreach (long pid in players) _footing.Remove(pid);
        var hidden = floors.Zones.Where(z => before.Zones.GetValueOrDefault(z.Key) != z.Value).Select(z => KeyValuePair.Create(z.Key, before.Zones.GetValueOrDefault(z.Key))).ToArray();
        (floors.Firm, floors.Zones) = before;
        foreach (long pid in players) { TellFloors(pid, floors); if (hidden.Length > 0) ShowZones(pid, hidden); }
    }

    /// <summary>A door of the map opens for good. Its figure goes as well.</summary>
    internal bool OpenDoor(int map, int scene, string name)
    {
        lock (_lock)
        {
            if (Origin.Of(map)?.Pieces.FirstOrDefault(p => p.Name == name) is not { } door) return false;
            foreach (var e in _enemies.Values.Where(e => e.Scene == scene && e.Puppet && e.Npc.Tid == door.Tid).ToArray())
            {
                _enemies.Remove(e.Npc.Uid);
                frameToViewers(scene, e.Npc.Uid, World.SyncLeave, World.Leave([e.Npc.Uid]));
            }
            var floors = FloorsOf(map, scene);
            foreach (var before in floors.Before.Values) before.Firm.Remove(door.Number);
            if (!floors.Firm.Remove(door.Number)) return false;
            foreach (long pid in PlayersOn(scene)) TellFloors(pid, floors);
            return true;
        }
    }
}
