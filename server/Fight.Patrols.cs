namespace CloudriseReborn;

/// <summary>
/// Enemies on patrol. The client knows the ways on which somebody walked in the original, how long he waited at each point and whether he walked in a circle or there and back (path_infos,
/// see <see cref="Dungeons.Round"/>). The group that stands where such a way begins walks along it as long as nobody fights it, all in step: whoever is behind is waited for. One who is
/// attacked has the whole group with him, and on a few ways all the other groups there too (<see cref="Dungeons.Round.Alarm"/>). They come back to where the fight took them off, and go on
/// from there.
/// </summary>
sealed partial class Fight
{
    const double PatrolSpeed = 150; // units per second, the steps of somebody who walks
    const double PatrolSeen = 9000; // they only walk while somebody is close enough to see it
    const double PatrolNear = 60;   // as good as there

    sealed class Squad(Dungeons.Round round)
    {
        public readonly List<Enemy> All = [];
        public int To;       // the point they go to
        public long Waits;   // since when they wait there
        bool _back;          // on the way back
        readonly Dictionary<(long, int), (double X, double Y, double Z)> _spots = [];

        public int Alarm => round.Alarm;
        public Enemy? Struck => All.Find(e => !e.Dead && e.Attackers.Count > 0);
        public bool Rested(long now) => now - Waits >= round.Waits[To];

        /// <summary>Each goes as far beside the way as he stood at its beginning. Where there is no room for that he goes on the way itself.</summary>
        public (double X, double Y, double Z) SpotOf(Enemy e)
        {
            if (_spots.TryGetValue((e.Npc.Uid, _back ? ~To : To), out var known)) return known;
            var p = round.Points[To];
            var (aside, along) = e.Npc.Walks is { } own ? (own.X, own.Y) : (0, 0);
            if (e.Npc.Walks is { Turns: true } && round.Points[Math.Clamp(To + (_back || round.Circle && To == 0 ? 1 : -1), 0, round.Points.Length - 1)] is var last && (last[0] != p[0] || last[1] != p[1]))
            {
                var (sin, cos) = Math.SinCos(round.Circle && To == 0 ? Math.Atan2(p[1] - round.Points[^1][1], p[0] - round.Points[^1][0]) : Math.Atan2(p[1] - last[1], p[0] - last[0]));
                (aside, along) = (aside * cos - along * sin, aside * sin + along * cos);
            }
            if (Walkways.On(e.Map) is { } ways && !(ways.Has(p[0] + aside, p[1] + along, p[2]) && ways.IsStraight(p[0], p[1], p[2], p[0] + aside, p[1] + along))) (aside, along) = (0, 0);
            return _spots[(e.Npc.Uid, _back ? ~To : To)] = (p[0] + aside, p[1] + along, p[2]);
        }

        public void TurnTo()
        {
            int last = round.Points.Length - 1;
            Waits = 0;
            if (round.Circle) { To = To == last ? 0 : To + 1; return; }
            if (To == last) _back = true; else if (To == 0) _back = false;
            To += _back ? -1 : 1;
        }
    }

    readonly Dictionary<long, Squad> _squads = []; // by the number of the group

    void Enlist(Enemy e)
    {
        if (e.Npc.Walks is not { } own) return;
        // They begin with the point closest to them, usually the first
        if (!_squads.TryGetValue(own.Band, out var band)) _squads[own.Band] = band = new(own.Round) { To = own.Round.Points.Index().MinBy(p => Way(e.Npc, p.Item[0], p.Item[1])).Index };
        band.All.Add(e);
    }

    /// <summary>The next steps of all patrols. Called with the lock held.</summary>
    void March(long now)
    {
        if (_squads.Count == 0) return;
        bool walk = (OtherRules ?? Config.Now.Enemies).Stroll;
        foreach (var (number, band) in _squads.ToArray())
        {
            band.All.RemoveAll(e => e.Dead || _enemies.GetValueOrDefault(e.Npc.Uid) != e);
            if (band.All.Count == 0) { _squads.Remove(number); continue; }
            var first = band.All[0];
            var call = band.Alarm == 0 ? null : _squads.Values.Where(o => o.Alarm == band.Alarm && o.All.Exists(e => e.Scene == first.Scene)).Select(o => o.Struck).FirstOrDefault(e => e is not null);
            if (Rally(band, call, now) || !walk) continue;
            if (!playersOn(first.Scene).Any(pid => where(pid) is { } at && at.Scene == first.Scene && Way(first.Npc, at.X, at.Y) < PatrolSeen)) continue;
            foreach (var e in band.All) e.Home = e.Home with { X = e.Npc.X, Y = e.Npc.Y, Z = e.Npc.Z, Face = e.Npc.Face }; // a fight takes place where they are
            bool IsThere(Enemy e) => band.SpotOf(e) is var spot && Way(e.Npc, spot.X, spot.Y) < PatrolNear;
            if (band.All.TrueForAll(IsThere))
            {
                if (band.Waits == 0) band.Waits = now;
                if (!band.Rested(now)) continue;
                band.TurnTo();
            }
            foreach (var e in band.All)
                if (!IsThere(e) && band.SpotOf(e) is var (x, y, z)) SetOff(e, x, y, Floor.At(e.Map, x, y, z), PatrolSpeed, now);
        }
    }

    /// <summary>Whoever attacks one of them has all of them against him. True while they have something else to do than to walk.</summary>
    static bool Rally(Squad band, Enemy? call, long now)
    {
        if ((band.Struck ?? call) is { } struck)
        {
            foreach (var e in band.All)
                if (e.Attackers.Count == 0 && e.Aim == 0)
                {
                    e.Attackers.UnionWith(struck.Attackers);
                    e.NextAct = now;
                }
            return true;
        }
        return band.All.Exists(e => e.Aim != 0 || e.Goal is { Speed: > PatrolSpeed }); // on the way home
    }
}
