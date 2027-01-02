namespace CloudriseReborn;

/// <summary>
/// 幻雪, Driving Snow, the snowball fight of the winter festival (searches 50 and 51): everybody is a snowman and throws at everybody else. What a snowman can do comes from the programs of the client (buff
/// 1201, skills 381 to 384): he stands 120 points, a snowball takes 10 to 15 and twice as much on the head, the large one 80 every fifteen seconds, and after 24 of them he has to make new ones. Where one
/// begins and the blocks of ice of the small map stand in the tables of the original. The script of both maps is lost, so a point for every snowman knocked over and the five minutes are our own. The western
/// version had all of it but never opened it.
/// </summary>
sealed class Snow : Play
{
    internal static Modes.Mode? Small() => Modes.FromClient("snow", 50, "Driving Snow in the Realm of Truth", () => new Snow(), alone: true) is { } m ? m with { Extra = true } : null;
    internal static Modes.Mode? Large() => Modes.FromClient("snowfield", 51, "Driving Snow in Huaixiu Village", () => new Snow(), alone: true) is { } m ? m with { Extra = true } : null;

    const int Snowman = 1201, Begins = 9801, Ice = 8836;
    /// <summary>Somebody to throw at for whoever is alone, with the health of a player.</summary>
    public const int Dummy = 10027;
    const double Stands = 120;
    const int Dummies = 5;

    readonly Dictionary<long, Place> _at = [];
    readonly Dictionary<long, int> _falls = [];
    readonly List<Enemy> _dummies = [];
    int _came;
    long _looked;

    public override Modes.Board? Board => Modes.Snow;
    public override bool Fights => true;
    public override int RisesAfter => 3;
    public override bool Fits(int map) => PlacesOn(map).Any();
    static IEnumerable<float[]> PlacesOn(int map) => (Origin.Of(map)?.Folk ?? []).Where(f => f.Tid == Begins).Select(f => f.At);

    public override Place Start(Game.Contestant p) => _at.TryGetValue(p.Pid, out var at) ? at : _at[p.Pid] = Apart(p);

    /// <summary>A place as far as possible from everybody else, with the whole field before one's eyes.</summary>
    Place Apart(Game.Contestant p)
    {
        float[][] all = [.. PlacesOn(Of.Map)];
        var others = Of.Players.Where(o => o != p && !o.Gone).Select(o => Of.At(o) is { } at && at.Map == Of.Map ? at : _at.TryGetValue(o.Pid, out var from) ? from : (Place?)null).OfType<Place>().ToArray();
        float[] best = all.MaxBy(s => others.Length == 0 ? Of.Dice.NextDouble() : others.Min(o => Way(o, s)) + Of.Dice.NextDouble())!;
        double x = all.Average(s => s[0]), y = all.Average(s => s[1]);
        return new(Of.Map, best[0], best[1], best[2], (Math.Atan2(y - best[1], x - best[0]) * 180 / Math.PI + 360) % 360);
    }
    static double Way(Place at, float[] s) => Math.Sqrt(Math.Pow(at.X - s[0], 2) + Math.Pow(at.Y - s[1], 2));

    public override void Prepare()
    {
        foreach (var block in (Origin.Of(Of.Map)?.Folk ?? []).Where(f => f.Tid == Ice)) Of.Put(Ice, block.At);
        foreach (var p in Of.There) Of.Give(p, Snowman);
        Of.Tell("You are a snowman. 1 throws a snowball at what the cross points at, 2 takes aim, 3 makes new ones, 4 is a large one that hits everybody around it");
        Of.Tell(Of.There.Length > 1 ? "A point for everybody you knock over. A hit on the head counts twice" : "Nobody else is here, so a few snowmen hold still for you");
    }

    public override void Begin()
    {
        _came = Of.There.Length;
        if (_came == 1) for (int i = 0; i < Dummies; i++) PutDummy();
    }

    void PutDummy()
    {
        var taken = Of.There.Select(Of.At).OfType<Place>().Select(at => (at.X, at.Y)).Concat(_dummies.Where(d => !d.Dead).Select(d => ((double)d.Npc.X, (double)d.Npc.Y))).ToArray();
        if (PlacesOn(Of.Map).Where(s => taken.All(t => Math.Pow(t.Item1 - s[0], 2) + Math.Pow(t.Item2 - s[1], 2) > 300 * 300)).OrderBy(_ => Of.Dice.Next()).FirstOrDefault() is { } at
            && Of.Foe(Dummy, [at[0], at[1], at[2], Of.Dice.Next(360)], Levels.First, Stands / Stats.EnemyHealth(Levels.First)) is { } dummy) { dummy.Idle = true; _dummies.Add(dummy); }
    }

    public override void Tick(long now)
    {
        if (now - _looked < 500) return;
        _looked = now;
        foreach (var p in Of.Playing) if (!Of.IsDown(p) && !Of.Has(p, Snowman)) Of.Give(p, Snowman);
        if (_came == 1 && _dummies.Count(d => !d.Dead) < Dummies) PutDummy();
    }

    public override void Fell(Game.Contestant p, Game.Contestant? by)
    {
        _falls[p.Pid] = _falls.GetValueOrDefault(p.Pid) + 1;
        _at[p.Pid] = Apart(p);
        if (by is null || by == p) return;
        by.Points++;
        Of.Tell($"{by.Name} has knocked over {p.Name}");
    }

    public override void Risen(Game.Contestant p) => Of.Give(p, Snowman);
    public override void Slain(Enemy enemy, Game.Contestant? by) { if (by is not null) by.Points++; }

    public override bool IsDecided => _came > 1 && Of.There.Length < 2;
    public override IEnumerable<Game.Contestant> Order() => Of.There.OrderByDescending(p => p.Points).ThenBy(p => _falls.GetValueOrDefault(p.Pid));
    public override string Result(Game.Contestant p) => $"{p.Points:0} knocked over, {(_falls.GetValueOrDefault(p.Pid) is var falls && falls == 1 ? "once" : $"{falls} times")} knocked over";
}
