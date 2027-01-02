namespace CloudriseReborn;

/// <summary>
/// What the scripts of the dungeons did around a fight: who waits beside it until his turn comes, which buff somebody begins with, and who stands there as a friend. Only the original server had those scripts.
/// The programs of the skills and buffs are part of the client. They look for these buffs and names and do everything else, so only the first push is set by hand here.
/// </summary>
static class Stagings
{
    /// <summary>A buff somebody has as long as nobody fights him.</summary>
    public sealed record Opening(int Tid, int Buff)
    {
        /// <summary>A number the program of the buff expects: its name, and up to how many. Which one it is is chance.</summary>
        public (string Name, int Most)? Number { get; init; }
        /// <summary>Only on this difficulty, 0 for all.</summary>
        public int Only { get; init; }
        /// <summary>As long as he has it he does nothing.</summary>
        public bool Waits { get; init; }
        /// <summary>As long as he has it nobody sees him.</summary>
        public bool Hides { get; init; }
    }

    /// <summary>When one has fallen, another one gets a buff or loses it.</summary>
    public sealed record Turn(int Fallen, int Next, int Gives = 0, int Takes = 0);

    /// <summary>Somebody who helps the players and whom nobody can hurt, with the name the programs look for.</summary>
    public sealed record Friend(int Tid, string Name, float[] Place);

    public sealed record Staging(Opening[] Openings)
    {
        public Turn[] Turns { get; init; } = [];
        public Friend[] Friends { get; init; } = [];
    }

    static readonly Dictionary<int, Staging> All = new()
    {
        // Redwater Crypt: 2752 knows from which of eight sides the wind of the dragon comes, his skill chooses the next one. Qu Xiaoxi walks to where it does not blow.
        [1059] = new([new(15880, 2752) { Number = ("nNum", 8) }]) { Friends = [new(16813, "quxiaoxi", [-28952, 30650, -7570, 180])] },
        // Wuye Village: the second wolf waits (2746) and catches the blades of the first when he falls (2750), on extreme he joins him at half of his health (3000). Until both are down the third one lurks unseen
        // (2749), stabs people in the back and strikes where one of the wolves has thrown smoke.
        [1060] = new([new(15608, 3000) { Only = 7 }, new(15609, 2746) { Waits = true }, new(15610, 2749) { Hides = true }]) { Turns = [new(15608, 15609, Gives: 2750), new(15609, 15610, Takes: 2749)] },
    };

    public static Staging? Of(int map) => All.GetValueOrDefault(map);
    /// <summary>For the export: whom and which buffs the server has to know.</summary>
    public static IEnumerable<int> Figures => All.Values.SelectMany(s => s.Friends).Select(f => f.Tid);
    public static IEnumerable<(string Kind, int Id)> Named => All.Values.SelectMany(s => s.Openings.Select(o => o.Buff).Concat(s.Turns.SelectMany(t => new[] { t.Gives, t.Takes }))).Where(b => b != 0).Distinct().Select(b => ("buff", b));
}

sealed partial class Fight
{
    const int TriesToOpen = 3000, LongestWait = 8000; // milliseconds
    const int CanSelect = 58, CanHover = 59, BarShows = 67, NameShows = 68;
    static readonly (int Property, object Hidden, object Seen)[] Veil = [(19, 1L, 0L), (BarShows, false, true), (239, true, false), (CanSelect, false, true)]; // as the skills of somebody who lurks set them

    readonly HashSet<int> _furnished = []; // copies that have the movable pieces of their map

    /// <summary>The body of a boss who cannot be seen himself, the movable pieces of the map, and those who stand by the players in this fight. Called with the lock held.</summary>
    void Surround(Enemy e)
    {
        if (e.Npc.Shown is { } body) Place(new(body, e.Map, e.Scene), CanSelect, CanHover, BarShows, NameShows);
        if (e.Scene == e.Map) return;
        if (_furnished.Add(e.Scene))
            foreach (var p in Origin.Of(e.Map)?.Pieces.Where(p => p.On(e.Npc.Mode) && FloorsOf(e.Map, e.Scene) is var floors && (p.Number == 0 || floors.Firm.Contains(p.Number))) ?? [])
                if (Origin.LookOf(p.Tid) is { } look)
                {
                    var piece = Combat.Made(p.Tid, p.At, look);
                    Place(new(piece, e.Map, e.Scene), CanSelect, CanHover, BarShows, NameShows);
                    if (p.Name != "") _stage?.NameIt(e.Scene, p.Name, piece.Uid);
                }
        if (Stagings.Of(e.Map) is not { } staging) return;
        e.Openings = [.. staging.Openings.Where(o => o.Tid == e.Npc.Tid && (o.Only == 0 || o.Only == e.Npc.Mode))];
        if (e.Openings.Length == 0) return;
        foreach (var f in staging.Friends)
            if (!_enemies.Values.Any(o => o.Scene == e.Scene && o.Npc.Tid == f.Tid) && Combat.Create(f.Tid, new(e.Map, f.Place[0], f.Place[1], f.Place[2], f.Place[3])) is { } friend)
            {
                Place(new(friend, e.Map, e.Scene), CanSelect, BarShows);
                _stage?.NameIt(e.Scene, f.Name, friend.Uid);
            }

        void Place(Enemy figure, params int[] hidden)
        {
            figure.Airy = figure.Puppet = true;
            foreach (int property in hidden) figure.Seen[property] = false;
            _enemies[figure.Npc.Uid] = figure;
        }
    }

    /// <summary>Nobody fights him: he gets what he begins with. Whose turn has already come does not wait again.</summary>
    void Open(Enemy e, long now)
    {
        if (e.Openings.Length == 0 || now < e.NextOpening) return;
        e.NextOpening = now + TriesToOpen;
        foreach (var o in e.Openings)
        {
            if (Buffs.Has(e.Npc.Uid, o.Buff) || (o.Waits || o.Hides) && Stagings.Of(e.Map)!.Turns.Any(t => t.Next == e.Npc.Tid && !_enemies.Values.Any(f => f.Scene == e.Scene && f.Npc.Tid == t.Fallen && !f.Dead))) continue;
            Lua.Table? along = null;
            if (o.Number is { } number) (along = new())[number.Name] = (long)Random.Shared.Next(1, number.Most + 1);
            if (_stage is { ForEnemies: true } stage) stage.Take(e, o.Buff, 0, 1, along); else Buffs.Give(e.Npc.Uid, o.Buff, 1, 0, e.Npc.Uid);
            if (!o.Waits && !o.Hides || !Buffs.Has(e.Npc.Uid, o.Buff)) continue;
            e.Airy = true;
            if (o.Hides) Cover(e, true);
        }
    }

    bool Waits(Enemy e) => e.Openings.Length > 0 && e.Openings.Any(o => o.Waits && Buffs.Has(e.Npc.Uid, o.Buff));

    void Cover(Enemy e, bool on) { foreach (var (property, hidden, seen) in Veil) _stage?.Mark(e.Npc.Uid, property, on ? hidden : seen); }

    /// <summary>One has fallen: his body goes with him, and whoever waited for that comes.</summary>
    void HandOver(Enemy e)
    {
        if (e.Npc.Shown is { } body && _enemies.Remove(body.Uid)) frameToViewers(e.Scene, body.Uid, World.SyncLeave, World.Leave([body.Uid]));
        if (e.Scene == e.Map || e.Npc.Boss is false || Stagings.Of(e.Map) is not { } staging) return;
        foreach (var turn in staging.Turns.Where(t => t.Fallen == e.Npc.Tid))
            if (_enemies.Values.FirstOrDefault(o => o.Scene == e.Scene && o.Npc.Tid == turn.Next && !o.Dead) is { } next)
            {
                long life = next.Deaths;
                if (turn.Gives != 0 && _stage is { ForEnemies: true } stage) { stage.Take(next, turn.Gives, 0); _ = Later(LongestWait, () => { lock (_lock) if (next.Deaths == life) Release(next); }); }
                else Release(next);
            }
    }

    /// <summary>He waits no longer. Mostly a program has already taken the buff away.</summary>
    void Release(Enemy e)
    {
        foreach (var o in e.Openings.Where(o => o.Waits || o.Hides))
        {
            if (Buffs.Has(e.Npc.Uid, o.Buff)) Buffs.Remove(e.Npc.Uid, o.Buff);
            if (o.Hides) Cover(e, false);
        }
        e.Airy = false;
    }
}
