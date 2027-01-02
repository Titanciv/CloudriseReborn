using System.Text.RegularExpressions;

namespace CloudriseReborn;

/// <summary>
/// 荡尽修罗, Demon Elimination (search 31, map 2504): one group against hundreds of sailors, who sit in camps all around a bay. The tables of the original have everybody's place, the middle of each camp and the
/// portal that leads back from it to the start (Portal11 belongs to MusouCamp11). The script of the map is lost, so the rules are our own: the group takes the camps in any order, one is taken when its crew
/// is gone, and with all of them taken it has won. They are as strong as ordinary enemies of the group's level, it is their number that counts.
/// </summary>
sealed partial class Horde : Play
{
    internal static Modes.Mode? Mode() => Modes.FromClient("horde", 31, "Demon Elimination", () => new Horde());

    const double Reach = 4500;  // whoever sits farther from the next camp belongs to none
    const int Crew = 10;        // the map has the middle of camps nobody sits in any more
    const double Flee = 0.1;    // the last ones of a camp run away, or a single one behind a rock could cost the victory
    const int Back = 5796;      // the portal "Back to the start"

    sealed class Camp(string number)
    {
        public readonly string Number = number;
        public readonly List<Enemy> Left = [];
        public int Crew;
        public bool Taken;
    }
    readonly List<Camp> _camps = [];
    readonly Dictionary<long, Camp?> _of = []; // null: somebody on the way, who belongs to no camp
    readonly HashSet<long> _portals = [];
    int _fallen;

    public override int Seconds => 1200;
    public override bool Fits(int map) => CampsOf(map).Length > 0 && Origin.Of(map)?.Arrive is not null;
    public override Place Start(Game.Contestant p)
    {
        float[] at = Origin.Of(Of.Map)!.Arrive!;
        double turn = 2 * Math.PI * Array.IndexOf(Of.Players, p) / Of.Players.Length;
        return new(Of.Map, at[0] + 150 * Math.Cos(turn), at[1] + 150 * Math.Sin(turn), at[2], at[3]);
    }

    [GeneratedRegex(@"^MusouCamp(\d+)$")] private static partial Regex CampName();

    /// <summary>The camps somebody sits in, each with its crew. Where the map has a "Controller11" beside some of them, only those counted.</summary>
    static (string Number, Origin.Fellow[] Crew)[] CampsOf(int map)
    {
        if (Origin.Of(map) is not { } plan || Origin.CrewOf(map, 0) is not { } crew) return [];
        var middles = plan.Areas.Where(a => CampName().IsMatch(a.Key)).Select(a => (Number: CampName().Match(a.Key).Groups[1].Value, a.Value.X, a.Value.Y)).ToArray();
        if (middles.Where(m => plan.Folk.Any(f => f.Name == "Controller" + m.Number)).ToArray() is { Length: > 0 } led) middles = led;
        if (middles.Length == 0) return [];
        return [.. crew.Select(f => (Fellow: f, Camp: middles.MinBy(m => Way(m.X, m.Y, f.At)))).Where(x => Way(x.Camp.X, x.Camp.Y, x.Fellow.At) < Reach)
            .GroupBy(x => x.Camp).Where(g => g.Count() >= Crew).OrderBy(g => int.Parse(g.Key.Number)).Select(g => (g.Key.Number, g.Select(x => x.Fellow).ToArray()))];
    }
    static double Way(double x, double y, float[] at) => Math.Sqrt(Math.Pow(at[0] - x, 2) + Math.Pow(at[1] - y, 2));

    public override void Prepare()
    {
        int level = Of.Level;
        var camps = CampsOf(Of.Map);
        foreach (var (number, crew) in camps)
        {
            var camp = new Camp(number);
            foreach (var f in crew)
                if (Of.Foe(f.Tid, f.At, level, crowd: true) is { } enemy) { camp.Left.Add(enemy); _of[enemy.Npc.Uid] = camp; }
            camp.Crew = camp.Left.Count;
            _camps.Add(camp);
        }
        foreach (var f in Origin.CrewOf(Of.Map, 0)!.Except(camps.SelectMany(c => c.Crew))) if (Of.Foe(f.Tid, f.At, level, crowd: true) is { } enemy) _of[enemy.Npc.Uid] = null;
        Of.Track("Demon Elimination", Seconds, ("Camps taken", _camps.Count), ("Enemies driven off", _of.Count));
        Of.Halt(true);
        Of.Tell($"Take the {_camps.Count} camps around the bay, in any order. A portal leads back from each one you have taken");
    }

    public override void Begin() => Of.Halt(false);

    public override void Slain(Enemy enemy, Game.Contestant? by)
    {
        if (!_of.Remove(enemy.Npc.Uid, out var camp)) return;
        if (by is not null) by.Points++;
        Of.Counted(1, ++_fallen);
        camp?.Left.Remove(enemy);
        if (camp is null or { Taken: true } || camp.Left.Count > camp.Crew * Flee) return;
        camp.Taken = true;
        foreach (var e in camp.Left) { _of.Remove(e.Npc.Uid); Of.Dismiss(e); }
        camp.Left.Clear();
        int taken = _camps.Count(c => c.Taken);
        Of.Counted(0, taken);
        Of.Hint(taken == _camps.Count ? "The last camp is yours!" : $"Camp {taken} of {_camps.Count} is yours");
        if (taken < _camps.Count && Origin.Of(Of.Map)!.Folk.FirstOrDefault(f => f.Tid == Back && f.Name == "Portal" + camp.Number) is { } portal && Of.Put(Back, portal.At) is not 0 and var thing) _portals.Add(thing);
    }

    public override void Touched(Game.Contestant p, long thing) { if (_portals.Contains(thing)) Of.Move(p, Start(p)); }

    public override bool IsDecided => _camps.Count > 0 && _camps.All(c => c.Taken);
    public override void End()
    {
        int taken = _camps.Count(c => c.Taken);
        Of.TrackOver(taken == _camps.Count);
        Of.Tell(taken == _camps.Count ? $"The bay is free after {Rush.Clock(Environment.TickCount64 - Of.Began)}" : $"{taken} of {_camps.Count} camps are yours, {_fallen} enemies are gone");
    }
    public override string Result(Game.Contestant p) => $"{p.Points:0} enemies";
}
