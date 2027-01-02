using System.Text.Json;

namespace CloudriseReborn;

/// <summary>
/// 金番瓜盛筵, the pumpkin banquet of Halloween (search 215, map 2053), hide and seek in a hall. Half of the players are pumpkin spirits: they see what around them they can become (skill 2632), take its shape
/// and fly for a while (2633). The others seek: a pumpkin they throw shows whoever hides near it (2634), and two arrows are the end of a spirit (2635). All of that are programs of the client, and where the
/// things and the sweets lie stands in the tables of the original. Its script of the map is lost. Players wrote down how it went: the spirits hide before the others come in, after four minutes they have
/// won if one of them is left, and points come from the time, from sweets and from everybody who is found. How many points, and when a sweet comes back, are our own.
/// </summary>
sealed class PumpkinHunt : Play
{
    internal static Modes.Mode? Mode() => Modes.FromClient("pumpkins", 215, "The Pumpkin Banquet", () => new PumpkinHunt()) is { } m ? m with { Teams = 2, Size = Math.Max(1, m.Most / 2) } : null;

    /// <summary>
    /// Buffs. Core: what a spirit stands (500) and how long it can fly, it comes before the others. Spirit: its bar. Shape: its body. Seeker: the bar of the others, with their arrows. Edge: a thing that shows
    /// itself. Caught: a spirit fades away.
    /// </summary>
    const int Core = 4571, Spirit = 4478, Shape = 5175, Seeker = 4501, Arrows = 4570, Flies = 4511, Sight = 4522, Edge = 4545, Caught = 4645;
    const int Shows = 2632, Found = 12640015, Shot = 12640013; // the skill that shows the things, and what a pumpkin and an arrow do
    const int Sweet = 22825;
    static readonly int[] Things = [22580, 22581, 22582, 22583, 22584, 22737]; // pumpkins, cups, candles, cakes, buckets and little devils
    const string Body = "active_pumpkiner";
    const int Moves = 1320;
    const double Sees = 5000; // as far as the effect of the skill reaches
    const int SeesFor = 10_000;

    const int HideFor = 30, SeekFor = 240, FadesFor = 3000;
    // Our own, apart from what a sweet gives (combat/buff/4594)
    const int PerSecond = 1, PerSweet = 10, PerFind = 60, ForTheEnd = 60, SweetAgain = 20_000;
    const double Arm = 600, Waits = 700, MoreFlight = 10, MostFlight = 100;
    const int MoreArrows = 5;
    /// <summary>The middle of the hall, the gallery where the original let everybody begin, and the passage by which one comes into the hall.</summary>
    static readonly (double X, double Y, double Z, double Face) Hall = (0, -3000, 170, 90), Gallery = (316, 2911, 1050, 270), Door = (5300, -2500, 50, 180);

    readonly Queue<(long At, float[] Where)> _sweets = [];
    readonly Queue<(long At, Game.Contestant Who)> _fading = [];
    bool _seeking, _warned, _alone, _turned, _spiritsWon;
    long _seeksAt, _turnsAt, _second;

    public override Modes.Board? Board => Modes.Pumpkins;
    public override bool Fights => true;
    public override int Seconds => HideFor + SeekFor;
    public override bool Fits(int map) => Origin.Of(map) is { } plan && plan.Folk.Count(f => Things.Contains(f.Tid)) >= 20;
    static long In(double ms) => Environment.TickCount64 + (long)(ms * Game.ContestScale);

    bool Hides(Game.Contestant p) => p.Team == 0 != _turned;
    Game.Contestant[] Spirits => [.. Of.Playing.Where(Hides)];
    Game.Contestant[] Seekers => [.. Of.There.Where(p => !Hides(p))];

    public override Place Start(Game.Contestant p) => Beside(Hides(p) && !p.Out ? Hall : Gallery, p);
    Place Beside((double X, double Y, double Z, double Face) at, Game.Contestant p)
    {
        double turn = 2 * Math.PI * Array.IndexOf(Of.Players, p) / Of.Players.Length;
        return new(Of.Map, at.X + 200 * Math.Cos(turn), at.Y + 200 * Math.Sin(turn), at.Z, at.Face);
    }

    public override void Prepare()
    {
        foreach (var f in Origin.Of(Of.Map)!.Folk.Where(f => f.Tid == Sweet || Things.Contains(f.Tid))) Of.Put(f.Tid, f.At);
        foreach (var p in Of.There) Explain(p);
    }

    void Explain(Game.Contestant p)
    {
        if (Hides(p)) Of.Tell(p, $"You are a pumpkin spirit. Q shows what you can become, go there and use it. E lets you fly. Hide, the seekers come after {HideFor} seconds");
        else Of.Tell(p, "You are a seeker. Q throws a pumpkin that shows whoever hides near it, hold E and let go to shoot an arrow. Sweets give you more of them");
    }

    public override void Begin()
    {
        _alone = Of.There.Length == 1;
        (_seeksAt, _turnsAt) = (In(HideFor * 1000), In((HideFor + SeekFor / 2) * 1000));
        foreach (var p in Spirits) Become(p);
        if (_alone) Of.Tell("Nobody else is here, so you can try both sides. After half of the time you are a seeker");
    }

    void Become(Game.Contestant p)
    {
        Of.NeverFalls(p);
        Of.Give(p, Core);
        Of.Give(p, Spirit);
        Of.Wear(p, Shape, Body, Moves);
    }

    void Seek(Game.Contestant p)
    {
        Of.NeverFalls(p, false);
        Of.Give(p, Seeker);
        Of.Move(p, Beside(Door, p));
    }

    public override void Tick(long now)
    {
        if (!_seeking)
        {
            foreach (var p in Seekers) if (Of.At(p) is { } at && Start(p) is var wait && Math.Pow(at.X - wait.X, 2) + Math.Pow(at.Y - wait.Y, 2) > Waits * Waits) Of.Move(p, wait);
            if (!_warned && now >= _seeksAt - 10_000 * Game.ContestScale) { _warned = true; if (!_alone) Of.CountDown("The seekers come", 10); }
            if (now >= _seeksAt)
            {
                _seeking = true;
                foreach (var p in Seekers) Seek(p);
                if (!_alone) Of.Hint("The seekers are in the hall");
            }
        }
        if (_alone && !_turned && now >= _turnsAt) Turn();
        while (_fading.TryPeek(out var gone) && gone.At <= now)
        {
            var p = _fading.Dequeue().Who;
            foreach (int buff in new[] { Shape, Spirit, Core, Flies, Sight, Caught }) Of.Take(p, buff);
            Of.Plain(p);
            Of.Move(p, Beside(Gallery, p));
        }
        while (_sweets.TryPeek(out var sweet) && sweet.At <= now) Of.Put(Sweet, _sweets.Dequeue().Where);
        if (now < _second) return;
        _second = now + 1000;
        foreach (var p in Spirits) p.Points += PerSecond;
    }

    /// <summary>Whoever is alone sees the other side as well.</summary>
    void Turn()
    {
        var p = Of.There[0];
        foreach (int buff in new[] { Shape, Spirit, Core, Flies, Sight }) Of.Take(p, buff);
        Of.Plain(p);
        _turned = true;
        Explain(p);
        Seek(p);
    }

    public override void Used(Game.Contestant p, int skill)
    {
        if (skill != Shows || !Hides(p)) return;
        foreach (var (id, tid, _) in Of.Around(p, Sees).ToArray()) if (Things.Contains(tid)) Of.Glow(id, Edge, p, SeesFor);
    }

    public override void Touched(Game.Contestant p, long thing)
    {
        int tid = Of.KindOf(thing);
        if (p.Out || Of.PlaceOf(thing) is not { } there || Of.At(p) is not { } at || Math.Sqrt(Math.Pow(at.X - there.X, 2) + Math.Pow(at.Y - there.Y, 2) + Math.Pow(at.Z - there.Z, 2)) > Arm) return;
        if (tid == Sweet && (Hides(p) || _seeking))
        {
            Of.Away(thing);
            _sweets.Enqueue((In(SweetAgain), [(float)there.X, (float)there.Y, (float)there.Z, (float)there.Face]));
            p.Points += PerSweet;
            if (Hides(p)) Of.Raise(p, MoreFlight, MostFlight); else Of.Give(p, Arrows, stacks: MoreArrows);
        }
        else if (Hides(p) && Things.Contains(tid) && Modes.LookOf(tid) is { } look && look.TryGetValue("prop_base_model_id", out var model) && model.GetString() is { Length: > 0 } body)
            Of.Wear(p, Shape, body, size: look.TryGetValue("scale", out var scale) && scale is { ValueKind: JsonValueKind.Array } s && s.GetArrayLength() > 0 ? s[0].GetDouble() : 1, plain: true);
    }

    /// <summary>Whoever is hit stands there as he is. The program of the client sees to the body, the rest is done here.</summary>
    public override void Struck(Game.Contestant p, Game.Contestant? by, int effect) { if (effect is Found or Shot && Hides(p) && !p.Out) Of.Wear(p, Shape, Body, Moves); }

    public override void Fell(Game.Contestant p, Game.Contestant? by)
    {
        if (!Hides(p) || p.Out) return;
        p.Out = true;
        Of.Give(p, Caught, FadesFor);
        _fading.Enqueue((In(FadesFor), p));
        if (by is not null) by.Points += PerFind;
        int left = Spirits.Length;
        Of.Tell(by is null ? $"{p.Name} is out, {left} left" : $"{by.Name} has found {p.Name}, {left} left");
    }

    public override bool IsDecided => !_alone && _seeking && (Spirits.Length == 0 || Seekers.Length == 0);

    public override void End()
    {
        _spiritsWon = Spirits.Length > 0;
        foreach (var p in Spirits) p.Points += ForTheEnd;
        if (!_alone) Of.Tell(_spiritsWon ? "The pumpkin spirits have won" : "The seekers have found everybody");
    }
    public override IEnumerable<Game.Contestant> Order() => Of.There.OrderByDescending(p => Hides(p) == _spiritsWon).ThenByDescending(p => p.Points);
    public override string Result(Game.Contestant p) => $"{(Hides(p) ? "spirit" : "seeker")}, {p.Points:0} points";
}
