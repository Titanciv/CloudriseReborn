namespace CloudriseReborn;

/// <summary>
/// 长空奔云, Flight to the Clouds (search 70, maps 2024, 2027 and 2028): a race on flying mounts through a row of rings. Whoever is through the last one first has won. The rings and their order come from
/// the tables of the original (check_point_1 and so on). That one has to fly through all of them, and that the board counts on the way, is in the programs of the client (effect 13710014, buff 1762).
/// How close counts and how long a race lasts at most are our own, and the balls that give back strength and the boxes with surprises are not there yet.
/// </summary>
sealed class SkyRace : Play
{
    internal static Modes.Mode? Mode() => Modes.FromClient("race", 70, "Flight to the Clouds", () => new SkyRace(), alone: true);

    /// <summary>So close to the middle of a ring one has gone through it. Ahead: so many rings somebody sees at once, so that it is clear where it goes on.</summary>
    const double Ring = 1000;
    const int Ahead = 3, PerRing = 100;
    /// <summary>Where the way begins on the map that has no place for the start: buff 1762 measures from there.</summary>
    static readonly Dictionary<int, double[]> Starts = new() { [2024] = [-57130, -18644, 8440] };

    sealed class Flight { public int Next; public Place? Last; public readonly Dictionary<int, long> Rings = []; }
    readonly Dictionary<long, Flight> _flights = [];
    Origin.Someone[] _rings = [];
    Place _start = new(0, 0, 0, 0, 0);

    public override Modes.Board? Board => Modes.FlyRace;
    public override int Seconds => 600;
    public override bool Fits(int map) => RingsOf(map).Length > 1 && StartOf(map) is not null;

    static Origin.Someone[] RingsOf(int map) => [.. (Origin.Of(map)?.Folk ?? []).Where(f => NumberOf(f.Name) > 0).OrderBy(f => NumberOf(f.Name))];
    static int NumberOf(string name) => name.StartsWith("check_point_", StringComparison.Ordinal) && int.TryParse(name.AsSpan("check_point_".Length), out int n) ? n : 0;

    /// <summary>The place of the start, in the direction of the first ring.</summary>
    static Place? StartOf(int map)
    {
        if (RingsOf(map).FirstOrDefault() is not { } first) return null;
        double[]? at = Starts.GetValueOrDefault(map);
        if (at is null && Origin.Of(map)?.Areas.Values.Where(a => a.Corners.Length > 2 || a.Radius > 0).MinBy(a => Math.Pow(a.X - first.At[0], 2) + Math.Pow(a.Y - first.At[1], 2)) is { } area)
            at = area.Corners.Length > 2 ? [area.Corners.Average(c => c[0]), area.Corners.Average(c => c[1]), area.High] : [area.X, area.Y, area.High];
        if (at is null) return null;
        return new(map, at[0], at[1], Floor.At(map, at[0], at[1], at[2]), (Math.Atan2(first.At[1] - at[1], first.At[0] - at[0]) * 180 / Math.PI + 360) % 360);
    }

    public override Place Start(Game.Contestant p)
    {
        if (_start.Map != Of.Map) (_start, _rings) = (StartOf(Of.Map)!, RingsOf(Of.Map));
        int seat = Array.IndexOf(Of.Players, p);
        double aside = (seat + 1) / 2 * 250 * (seat % 2 == 0 ? 1 : -1), turn = (_start.Face + 90) * Math.PI / 180;
        return _start with { X = _start.X + aside * Math.Cos(turn), Y = _start.Y + aside * Math.Sin(turn) };
    }

    public override void Prepare()
    {
        Of.Tell($"Fly through all {_rings.Length} rings, one after the other. Get on your flying mount now");
        foreach (var p in Of.There) { _flights[p.Pid] = new(); ShowWay(p); }
    }

    public override void Tick(long now)
    {
        foreach (var p in Of.Playing)
        {
            if (Of.At(p) is not { } at || !_flights.TryGetValue(p.Pid, out var flight)) continue;
            var from = flight.Last is { } last && Far(last.X, last.Y, last.Z, at.X, at.Y, at.Z) < 6000 ? last : at;
            flight.Last = at;
            while (flight.Next < _rings.Length && Passed(from, at, _rings[flight.Next].At))
            {
                if (flight.Rings.Remove(flight.Next, out long ring)) Of.Away(ring);
                flight.Next++;
                if (flight.Next < _rings.Length) Of.Hint(p, $"{flight.Next} / {_rings.Length}");
                ShowWay(p);
            }
            if (flight.Next == _rings.Length)
            {
                Of.Finish(p);
                p.Points = _rings.Length * PerRing;
                int place = Of.Players.Count(o => o.Done != 0);
                Of.Hint(p, $"Number {place}!");
                Of.Tell($"{p.Name} is through the last ring as number {place}, after {p.Done / 1000.0:0.0} seconds");
                continue;
            }
            // Full rings, and how far it is to the next one, so that the board knows who is ahead at any time
            float[] to = _rings[flight.Next].At, before = flight.Next == 0 ? [(float)_start.X, (float)_start.Y, (float)_start.Z] : _rings[flight.Next - 1].At;
            double way = Math.Max(1, Far(before[0], before[1], before[2], to[0], to[1], to[2])), left = Far(at.X, at.Y, at.Z, to[0], to[1], to[2]);
            p.Points = flight.Next * PerRing + Math.Floor(Math.Clamp(1 - left / way, 0, 0.99) * PerRing);
        }
    }

    /// <summary>The next rings are there for him, those further on are not yet.</summary>
    void ShowWay(Game.Contestant p)
    {
        var flight = _flights[p.Pid];
        for (int i = flight.Next; i < Math.Min(_rings.Length, flight.Next + Ahead); i++)
            if (!flight.Rings.ContainsKey(i)) flight.Rings[i] = Of.Put(_rings[i].Tid, _rings[i].At, only: [p]);
    }

    public override void Left(Game.Contestant p) { if (_flights.Remove(p.Pid, out var flight)) foreach (long ring in flight.Rings.Values) Of.Away(ring); }

    public override string Result(Game.Contestant p) => p.Done != 0 ? $"{p.Done / 1000.0:0.0} seconds" : $"{_flights.GetValueOrDefault(p.Pid)?.Next ?? 0} of {_rings.Length} rings";

    static double Far(double x, double y, double z, double tx, double ty, double tz) => Math.Sqrt((x - tx) * (x - tx) + (y - ty) * (y - ty) + (z - tz) * (z - tz));

    /// <summary>Whether the way between two places leads through a ring. Somebody fast is far in front of it at one moment and far behind it at the next.</summary>
    internal static bool Passed(Place from, Place to, float[] ring)
    {
        double x = to.X - from.X, y = to.Y - from.Y, z = to.Z - from.Z, length = x * x + y * y + z * z;
        double part = length < 1 ? 0 : Math.Clamp(((ring[0] - from.X) * x + (ring[1] - from.Y) * y + (ring[2] - from.Z) * z) / length, 0, 1);
        return Far(from.X + part * x, from.Y + part * y, from.Z + part * z, ring[0], ring[1], ring[2]) <= Ring;
    }
}
