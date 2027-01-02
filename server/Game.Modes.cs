using System.Collections.Concurrent;
using System.Text.Json;

namespace CloudriseReborn;

/// <summary>
/// The small games from the first to the last moment, see <see cref="Modes"/>: who has signed up, putting a game together, the way there, the countdown, the board of the client, the end, the prizes and
/// the way back. What happens in between is up to the rules of the game (<see cref="Play"/>).
/// </summary>
sealed partial class Game
{
    internal enum ContestStep { Called, Gathering, Countdown, Running, Over }

    /// <summary>Somebody in a small game. Points and Done, when he was at the goal, say how good he is. Out: he can no longer win, but he may look on.</summary>
    internal sealed class Contestant(long pid, string name, int team)
    {
        public readonly long Pid = pid;
        public readonly string Name = name;
        public readonly int Team = team;
        public double Points;
        public long Done;
        public bool There, Gone, Out;
        /// <summary>The player who has just struck him down, until the rules have heard of it.</summary>
        internal long BeatenBy;
        internal double Shown = double.NaN; // what his line on the board says
        internal long Rises;
    }

    /// <summary>One small game that is being played, and what its rules can do with it. Times are those of <see cref="Environment.TickCount64"/>.</summary>
    internal sealed class Contest(Game game, int id, Modes.Mode mode, int map, Play play, Contestant[] players)
    {
        public readonly int Id = id;
        public readonly Modes.Mode Mode = mode;
        public readonly Play Play = play;
        public readonly Contestant[] Players = players;
        public readonly Random Dice = new();
        /// <summary>The map it is on now. A game may go on to another one, see <see cref="MoveOn"/>.</summary>
        public int Map { get; internal set; } = map;
        public Instance? Copy { get; internal set; }
        public ContestStep Step { get; internal set; }
        public long Began { get; internal set; }
        internal long Until;
        internal readonly List<Instance> _left = []; // the maps it has been on, until nobody is there any more
        internal readonly ConcurrentQueue<Action> News = [];
        readonly Lock _gate = new();
        readonly SortedDictionary<string, object?> _values = new(StringComparer.Ordinal), _fresh = new(StringComparer.Ordinal);

        public Contestant? Of(long pid) => Array.Find(Players, p => p.Pid == pid && !p.Gone);
        public Contestant[] There => [.. Players.Where(p => p.There && !p.Gone)];
        /// <summary>Who can still win: there, not out, not yet at the goal.</summary>
        public Contestant[] Playing => [.. Players.Where(p => p is { There: true, Gone: false, Out: false, Done: 0 })];
        public int Scene => Copy?.Uid ?? 0;
        public Fight Fight => game._fight;

        // ---- what the rules can do ----

        public Place? At(Contestant p) => game.Player(p.Pid) is { InWorld: true } c && c.Place.Copy == Copy ? c.Place : null;
        public void Tell(string text) { foreach (var p in There) Tell(p, text); }
        public void Tell(Contestant p, string text) { if (At(p) is not null) _ = Game.Tell(game.Player(p.Pid)!, text, CancellationToken.None); }
        public void Tell(Modes.Line line) { foreach (var p in There) if (At(p) is not null) _ = Game.Tell(game.Player(p.Pid)!, line, CancellationToken.None); }
        /// <summary>Large letters in the middle of the screen.</summary>
        public void Hint(string text) { foreach (var p in There) Hint(p, text); }
        public void Hint(Contestant p, string text) => Call(p, "ActivityHint", "ShowHint", text, "", 2L, 2500L, 1L, 0L);
        public void Hint(Modes.Line line) { foreach (var p in There) Call(p, "ActivityHint", "ShowHint", line.ForClient(), "", 2L, 2500L, 1L, 0L); }
        /// <summary>The countdown of the client, with its sound.</summary>
        public void CountDown(string text, int seconds) { foreach (var p in There) Call(p, "ActivityHint", "ShowHint", text, "", 2L, 2500L, 1L, seconds * 1000L); }
        /// <summary>A function of the client by the name of its window or module.</summary>
        public void Call(Contestant p, params object?[] what) { if (At(p) is not null) game.Player(p.Pid)?.Post(World.ScriptFrame, Pickle.Pack([World.InvokeClient, .. what])); }

        /// <summary>A value of the map. The clients see it, and so does whoever arrives later.</summary>
        public void Show(string path, object? value) { lock (_gate) { _values[path] = value; _fresh[path] = value; } }
        public object? Shown(string path) { lock (_gate) return _values.GetValueOrDefault(path); }

        public void Move(Contestant p, Place to)
        {
            if (At(p) is not null && game.Player(p.Pid) is { } c) game.Soon(c, () => At(p) is null ? Task.CompletedTask : game.LiftTo(c, to with { Map = Map, Copy = Copy }, CancellationToken.None, quick: true));
        }
        /// <summary>He is well again and stands at his start.</summary>
        public void Renew(Contestant p)
        {
            p.Rises = 0;
            game._fight.Refresh(p.Pid);
            if (Play.Fights) game._fight.Spare(p.Pid, (int)(SparedFor * ContestScale));
            Play.Risen(p);
            Move(p, Play.Start(p));
        }
        /// <summary>A buff of the client with all its program does. It ends with the game at the latest.</summary>
        public void Give(Contestant p, int buff, int ms = 0, int stacks = 1) => game._fight.GameBuff(p.Pid, buff, ms, stacks);
        /// <summary>
        /// The body of somebody or something else. Buff: one of the client that is there for this and takes the body from what it gets along, like that of Halloween (5175). Size: as the rows of the figures have
        /// it. Plain: nobody can choose him and nothing stands above him, as if he were a thing.
        /// </summary>
        public void Wear(Contestant p, int buff, string model, int moves = 0, double size = 1, bool plain = false)
        {
            string large = size == 1 ? "" : size.ToString(System.Globalization.CultureInfo.InvariantCulture);
            var body = new Lua.Table { [1L] = model, [5L] = 1L, [6L] = 0L, [7L] = 1L, [8L] = 1L, [18L] = 1L };
            if (moves != 0) (body[2L], body[12L]) = ((long)moves, (long)moves);
            game._fight.LoseGameBuff(p.Pid, buff);
            game._fight.GameBuff(p.Pid, buff, along: new() { ["transform_params"] = body, ["nNpcScale"] = large });
            game._fight.GameSet(p.Pid, Fight.BodySize, large);
            foreach (int shows in new[] { 58, 67, 68 }) game._fight.GameSet(p.Pid, shows, !plain); // one can choose him, his health, his name
        }
        /// <summary>After another body: his own size, and one can choose him again.</summary>
        public void Plain(Contestant p) { game._fight.GameSet(p.Pid, Fight.BodySize, ""); foreach (int shows in new[] { 58, 67, 68 }) game._fight.GameSet(p.Pid, shows, true); }
        /// <summary>He gets more of the second energy of the client, which has a bar of its own: how long he can fly, how many snowballs he has.</summary>
        public void Raise(Contestant p, double by, double most) => game._fight.GameRaise(p.Pid, Resources.Extra, by, most);
        public void Take(Contestant p, int buff) => game._fight.LoseGameBuff(p.Pid, buff);
        public bool Has(Contestant p, int buff) => game._fight.HasBuff(p.Pid, buff);
        /// <summary>He does not lie there when he has no health left. The rules hear of it all the same (<see cref="Play.Fell"/>) and decide what becomes of him.</summary>
        public void NeverFalls(Contestant p, bool so = true) => game._fight.NeverFalls(p.Pid, so);
        public bool IsDown(Contestant p) => game._fight.DeathOf(p.Pid) is not null;
        /// <summary>A bar with the skills of the game in the place of his own, 0 for his own.</summary>
        public void Bar(Contestant p, int bar) => game._fight.GameBar(p.Pid, bar);
        public void Finish(Contestant p) { if (p.Done == 0) p.Done = Math.Max(1, Environment.TickCount64 - Began); }
        /// <summary>Everybody goes on to another map. The game goes on once they are there, with a new countdown.</summary>
        public void MoveOn(Instance to)
        {
            var old = Copy;
            (Map, Copy, Step, Until) = (to.Map, to, ContestStep.Gathering, Environment.TickCount64 + ArrivesWithin);
            to.Contest = this;
            if (old is not null) _left.Add(old);
            foreach (var p in There)
            {
                p.There = false;
                if (game.Player(p.Pid) is { } c) game.Soon(c, () => c.Place.Copy != old || !c.InWorld ? Task.CompletedTask : game.GoTo(c, Play.Start(p) with { Map = Map, Copy = Copy }, CancellationToken.None));
            }
        }

        // ---- the tracker ----

        LuaTable? _track;
        long _stands; // since when its clock stands still
        /// <summary>
        /// The tracker of the client for its timed trials (modules/trailquest): a title, lines that count up, and a clock that can stand still. For games on maps that have no board. It stays from one map to the
        /// next.
        /// </summary>
        public void Track(string title, double seconds, params (string Text, int Of)[] lines)
        {
            _track = new LuaTable().Set("ID", 1_000_000L + Id).Set("Name", title).Set("status", 2L).Set("__target_count", (long)lines.Length).Set("progress", new LuaTable([.. lines.Select(_ => (object?)0L)])).Set("SceneBuff", new LuaTable())
                .Set("starttime", World.Moment).Set("activetime", (long)(seconds * 1000)).Set("pausetime", 0L).Set("total_pause", 0L);
            foreach (var (i, (text, of)) in lines.Index()) _track.Set($"TargetCustomDescription{i + 1}", text).Set($"TargetCustomProgress{i + 1}", (long)of);
            _stands = 0;
            foreach (var p in There) Follow(p);
        }
        /// <summary>How far one of its lines is. The first one is 0.</summary>
        public void Counted(int line, int count)
        {
            if (_track?["progress"] is not LuaTable progress || progress.Array[line] is long was && was == count) return;
            progress.Array[line] = (long)count;
            ToAll(754, new LuaTable().Set("ID", _track["ID"]).Set("prop", "progress").Set("value", progress));
        }
        /// <summary>The clock stands still from now on, or it goes on.</summary>
        public void Halt(bool stands)
        {
            if (_track is null || stands == _stands > 0) return;
            if (!stands) _track.Set("total_pause", (long)_track["total_pause"]! + World.Moment - _stands);
            _stands = stands ? World.Moment : 0;
            _track.Set("pausetime", _stands);
            ToAll(749, new LuaTable().Set("ID", _track["ID"]).Set("starttime", _track["starttime"]).Set("total_pause", _track["total_pause"]).Set("activetime", _track["activetime"]).Set("pausetime", _stands));
        }
        public void TrackOver(bool won) { if (_track is null) return; Halt(true); _track.Set("status", won ? 3L : 4L); ToAll(427, new LuaTable().Set("ID", _track["ID"]).Set("status", won ? 3L : 4L)); }
        internal void Follow(Contestant p) { if (_track is not null && game.Player(p.Pid) is { } c) c.Post(World.ScriptFrame, Pickle.Pack(440, _track)); }
        internal void Unfollow(Contestant p) { if (_track is not null && game.Player(p.Pid) is { } c) c.Post(World.ScriptFrame, Pickle.Pack(619, _track["ID"])); }
        void ToAll(int message, LuaTable about) { var frame = Pickle.Pack(message, about); foreach (var p in There) game.Player(p.Pid)?.Post(World.ScriptFrame, frame); }

        // ---- things on the map ----

        /// <summary>Something the game has put there. Only: whoever it is for, null for everybody. GoneFor: who has taken it already, while the others still see it.</summary>
        sealed record Thing(Quests.Npc Npc, HashSet<long>? Only)
        {
            public readonly HashSet<long> SeenBy = [], GoneFor = [];
            public bool For(long pid) => (Only?.Contains(pid) ?? true) && !GoneFor.Contains(pid);
        }
        readonly Dictionary<long, Thing> _things = [];
        int _lastThing;
        long _looked;
        // So many a client shows at once without trouble, and from so far away one can make them out
        const double Near = 15000, Far = 18000;

        /// <summary>Puts a figure of the client there: a ring, a ball, a signpost. Nobody can fight it. Returns its number, 0 if this content does not know it.</summary>
        public long Put(int tid, double x, double y, double z, double face = 0, double size = 0, Contestant[]? only = null)
        {
            if (Modes.LookOf(tid) is not { } look) return 0;
            if (size > 0) look = new(look) { ["scale"] = JsonSerializer.SerializeToElement(new[] { size, size }) };
            long uid = Modes.UidOf(Id, ++_lastThing);
            _things[uid] = new(new(tid, uid, (float)x, (float)y, (float)z, (float)face, look), only is null ? null : [.. only.Select(p => p.Pid)]);
            return uid;
        }
        public long Put(int tid, float[] at, double size = 0, Contestant[]? only = null) => Put(tid, at[0], at[1], at[2], at.Length > 3 ? at[3] : 0, size, only);
        /// <summary>It is gone, for everybody or only for one.</summary>
        public void Away(long thing, Contestant? only = null)
        {
            if (!_things.TryGetValue(thing, out var t)) return;
            if (only is null) _things.Remove(thing); else t.GoneFor.Add(only.Pid);
            foreach (long pid in only is null ? [.. t.SeenBy] : new[] { only.Pid }) if (t.SeenBy.Remove(pid) && game.Player(pid) is { } c) PutAway(c, thing);
        }
        /// <summary>The things closer to a player than this, the nearest first. Height counts as well.</summary>
        public IEnumerable<(long Id, int Tid, double Far)> Around(Contestant p, double within) => At(p) is not { } at ? [] : _things.Where(t => t.Value.For(p.Pid))
            .Select(t => (t.Key, t.Value.Npc.Tid, Math.Sqrt(Math.Pow(t.Value.Npc.X - at.X, 2) + Math.Pow(t.Value.Npc.Y - at.Y, 2) + Math.Pow(t.Value.Npc.Z - at.Z, 2)))).Where(t => t.Item3 <= within).OrderBy(t => t.Item3);
        internal bool Has(long thing) => _things.ContainsKey(thing);
        public int KindOf(long thing) => _things.TryGetValue(thing, out var t) ? t.Npc.Tid : 0;
        public Place? PlaceOf(long thing) => _things.TryGetValue(thing, out var t) ? new(Map, t.Npc.X, t.Npc.Y, t.Npc.Z, t.Npc.Face) : null;

        /// <summary>A thing looks different for one player for a while, by an effect of the client: it has a bright edge around it, or fades away.</summary>
        public void Glow(long thing, int buff, Contestant p, int ms)
        {
            if (!_things.TryGetValue(thing, out var t) || !t.SeenBy.Contains(p.Pid) || game.Player(p.Pid) is not { } c) return;
            long uid = Interlocked.Increment(ref _glows);
            c.Post(World.ScriptFrame, Pickle.Pack(Buffs.OnThing(thing, buff, p.Pid, ms, uid)));
            _dims.Enqueue((Environment.TickCount64 + ms, p, thing, uid), Environment.TickCount64 + ms);
        }
        readonly PriorityQueue<(long At, Contestant Who, long Thing, long Uid), long> _dims = new();
        static long _glows = 1_600_000_000;
        void Dim(long now) { while (_dims.TryPeek(out var next, out _) && next.At <= now) { _dims.Dequeue(); game.Player(next.Who.Pid)?.Post(World.ScriptFrame, Pickle.Pack(Buffs.OffThing(next.Thing, next.Uid))); } }

        /// <summary>A few times a second: everybody sees what is near him. There can be hundreds of things on a map.</summary>
        internal void Look(long now)
        {
            if (_things.Count == 0 || now - _looked < 300) return;
            _looked = now;
            Dim(now);
            foreach (var p in There)
            {
                if (At(p) is not { } at || game.Player(p.Pid) is not { } c) continue;
                foreach (var (uid, t) in _things)
                {
                    double far = Math.Max(Math.Abs(t.Npc.X - at.X), Math.Abs(t.Npc.Y - at.Y));
                    bool sees = t.SeenBy.Contains(p.Pid) && c.Sees(uid);
                    if (!sees && far < Near && t.For(p.Pid))
                    {
                        t.SeenBy.Add(p.Pid);
                        c.Show(uid);
                        c.Post(World.SyncEnter, World.EnterNpc(t.Npc));
                        c.Post(World.SyncEnterFinish, World.EnterFinish(uid));
                    }
                    else if (sees && far > Far) { t.SeenBy.Remove(p.Pid); PutAway(c, uid); }
                }
            }
        }

        /// <summary>A copy of a dungeon with nobody in it but the bosses of one stop, and the way to them open. Before: how many bosses have fallen already, for <see cref="Rush.Settings.Harder"/>.</summary>
        public Instance? OpenBoss(Rush.Target target, int before)
        {
            var (rules, d) = (Rush.Rules, Dungeons.All[target.Map]);
            int level = rules.Level + rules.Harder * before;
            return game._instances.Open($"contest:{Id}:{before}", Dungeons.Arrival(target.Map, target.Stop), target.Mode, Config.Now.Dungeons.MostCopies, i =>
            {
                i.Contest = this;
                foreach (var b in target.Bosses)
                    game._fight.Add(Dungeons.Spawn(d.Modes[target.Mode], target.Mode, level > b.Levels.GetValueOrDefault(target.Mode) ? b with { Levels = new Dictionary<int, int> { [target.Mode] = level } } : b, d.Raid), target.Map, i.Uid);
                if (Scenes.TryGetValue(target.Map, out var films)) foreach (var film in films) i.See("released/" + film.Name);
                game.OpenGates(i);
            });
        }

        /// <summary>
        /// An enemy that can be fought, as strong as usual for the level. Returns it, or null if this content does not know it. Crowd: one of so many that a player only gets those around him, his client does not
        /// load hundreds at once.
        /// </summary>
        public Enemy? Foe(int tid, float[] at, int level, double health = 1, double power = 1, bool boss = false, bool crowd = false)
        {
            if (Modes.LookOf(tid) is not { } look) return null;
            if (crowd) IsCrowded = true;
            return game._fight.Add(new(tid, Interlocked.Increment(ref _foes), at[0], at[1], at[2], at.Length > 3 ? at[3] : 0, look, level, crowd ? Origin.Here : "") { Size = health, Power = power, Boss = boss }, Scene);
        }
        /// <summary>It is no longer there, without a victory for anybody.</summary>
        public void Dismiss(Enemy enemy) => game._fight.TakeOff([enemy.Npc.Uid]);
        internal bool IsCrowded { get; private set; }
        /// <summary>The level of those who came, on average, for the enemies of a game.</summary>
        public int Level => There.Select(p => game.Player(p.Pid)?.Items?.Level ?? 0).Where(l => l > 0).DefaultIfEmpty(Levels.First).Average() is var level ? (int)Math.Round(level) : Levels.First;
        static long _foes = Modes.FirstFoe;

        // ---- for the frame ----

        /// <summary>Something has happened. The rules hear of it with their next turn, one thing after the other.</summary>
        internal void Hears(Action what) { if (Step is ContestStep.Running or ContestStep.Countdown) News.Enqueue(what); }

        internal void ShowBoard(bool started, bool over, long endsIn)
        {
            if (Play.Board is not { } b) return;
            Show(b.State + b.Started, started);
            if (b.Over != "") Show(b.State + b.Over, over);
            long then = World.Moment + endsIn;
            Show(b.State + b.Ends, then);
            if (b.Begins is { } begins && !started) Show(b.State + begins, then);
        }

        /// <summary>Names and points for the board, only what has changed.</summary>
        internal void Count()
        {
            if (Play.Board is not { } b) return;
            bool teams = b.Leaders is not null;
            foreach (var p in Players.Where(p => p.There && p.Points != p.Shown))
            {
                if (double.IsNaN(p.Shown))
                {
                    Show(Modes.Board.PlayersOf(b.Record), new LuaTable([.. Players.Where(o => o.There).Select(o => (object?)o.Pid)]));
                    Show(Modes.Board.Property(b.Record, p.Pid, Modes.Board.Name), p.Name);
                }
                p.Shown = p.Points;
                if (!teams) Show(Modes.Board.Value(b.Record, p.Pid, b.Points), (long)Math.Round(p.Points));
            }
            if (!teams) return;
            var of = Players.Where(p => p.There).GroupBy(p => p.Team).ToArray();
            var all = new LuaTable([.. of.Select(g => (object?)g.First().Pid)]);
            if (Shown(Modes.Board.PlayersOf(b.Leaders!)) is not LuaTable old || !old.Array.SequenceEqual(all.Array)) Show(Modes.Board.PlayersOf(b.Leaders!), all);
            foreach (var team in of)
            {
                long leader = team.First().Pid, points = (long)Math.Round(team.Sum(p => p.Points));
                if (Shown(Modes.Board.Value(b.Leaders!, leader, b.Points)) is long was && was == points) continue;
                Show(Modes.Board.Property(b.Leaders!, leader, Modes.Board.Name), team.First().Name);
                Show(Modes.Board.Value(b.Leaders!, leader, b.Points), points);
                foreach (var p in team) Show(Modes.Board.Value(b.Record, p.Pid, b.Leader), leader);
            }
        }

        /// <summary>What is new on the map goes to everybody there. All: what somebody has to know who has just arrived.</summary>
        internal LuaTable? NewValues(bool all = false)
        {
            lock (_gate)
            {
                var from = all ? _values : _fresh;
                if (from.Count == 0) return null;
                var table = new LuaTable();
                foreach (var (path, value) in from) table.Set(path, value);
                if (!all) _fresh.Clear();
                return table;
            }
        }
    }

    /// <summary>A player or a group that waits for a small game, the leader first.</summary>
    sealed class Entrant(Modes.Mode mode, Connection[] players, long team, string[] words)
    {
        public readonly string[] Words = words;
        public readonly Modes.Mode Mode = mode;
        public readonly Connection[] Players = players;
        public readonly long Team = team, Since = Environment.TickCount64, Clock = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
    }

    const int CalledBefore = 5_000, LooksOn = 12_000, SparedFor = 4_000;
    /// <summary>Tests do not want to wait.</summary>
    internal static double ContestScale { get => OwnContestScale.Now; set => OwnContestScale.Now = value; }
    static readonly Setting<double> OwnContestScale = new(1);
    static long InContest(double milliseconds) => Environment.TickCount64 + (long)(milliseconds * ContestScale);

    readonly Lock _entrantGate = new();
    readonly List<Entrant> _entrants = [];       // in the order of signing up
    readonly Dictionary<string, long> _hurry = []; // games that do not wait for more, and since when
    const int HoldsOn = 10_000; // but for those on the list who are still in a fight or on their way
    readonly ConcurrentDictionary<int, Contest> _contests = [];
    int _lastContest;
    /// <summary>Numbers of contests for the fight, apart from those of the arena.</summary>
    static int TeamFight(Contest m) => 1_000_000 + m.Id;

    Contest? ContestOf(long pid) => _contests.Values.FirstOrDefault(m => m.Of(pid) is not null);
    Entrant? EntrantOf(Connection c) { lock (_entrantGate) return _entrants.Find(e => e.Players.Contains(c)); }

    /// <summary>Does something with a player as soon as nothing else is done with him.</summary>
    void Soon(Connection c, Func<Task> what) => _ = Task.Run(async () =>
    {
        try { await With(c, CancellationToken.None, what); }
        catch (Exception e) when (e is not OutOfMemoryException) { c.Log("Small game: " + e.Message); }
    });

    /// <summary>On arrival: what the board of the client has to know.</summary>
    async Task SendContest(Connection c, CancellationToken stop)
    {
        if (c.Place.Copy?.Contest is not { } m || m.Of(Pid(c.Selected!)) is not { } p) return;
        if (m.NewValues(all: true) is { } values) await c.Send(stop, SceneValues, c.Place.Scene, values);
        m.Follow(p);
    }

    /// <summary>A player has clicked on a thing of his game.</summary>
    bool GameTalk(Connection c, long uid)
    {
        if (c.Place.Copy?.Contest is not { } m || !m.Has(uid) || m.Of(Pid(c.Selected!)) is not { } p) return false;
        m.Hears(() => m.Play.Touched(p, uid));
        return true;
    }

    static Task Tell(Connection c, Modes.Line line, CancellationToken stop)
    {
        c.Heard?.Enqueue(line.Text);
        return c.Selected is { } me ? c.Send(stop, World.ChatMessage, 0L, World.PlayerLink(me), line.ForClient("Server: "), null) : Task.CompletedTask;
    }

    // ---- signing up ----

    /// <summary>What the client sends about one of its searches (modules/queue), here for a small game.</summary>
    bool ModeMessage(Connection c, Modes.Mode mode, int msg, object?[] a)
    {
        switch (msg)
        {
            case Finder.Join: if (SignUp(c, mode, a.ElementAtOrDefault(1) is true) is { } why) _ = Tell(c, why, CancellationToken.None); return true;
            case Finder.Cancel: Withdraw(c, $"{NameOf(c)} has signed your group off"); return true;
            case Finder.Ask:
                _ = EntrantOf(c) is { } e && e.Mode == mode ? c.Send(CancellationToken.None, Finder.State, mode.Id, 0L, true, 0L, new LuaTable().Set("state", 0L), e.Clock, null, null, null)
                    : c.Send(CancellationToken.None, Finder.State, mode.Id, 0L, false);
                return true;
            case Finder.Answer or Finder.Roles: return true; // nobody is asked here
            default: return false;
        }
    }

    /// <summary>An administrator can try a closed game out as well, also with his group.</summary>
    static bool MayPlay(Connection c, Modes.Mode mode) => Modes.IsOpen(mode) || c.Admin && Modes.Rules.Enabled;

    /// <summary>Puts a player on the list, or the whole group of its leader. Returns why not.</summary>
    string? SignUp(Connection c, Modes.Mode mode, bool alone, params string[] words)
    {
        if (!MayPlay(c, mode)) return $"{mode.Title} is closed on this server";
        if (mode.New().Chosen(words) is { } wrong) return wrong;
        long pid = Pid(c.Selected!);
        if (ContestOf(pid) is not null || MatchOf(pid) is not null) return "You are in a game already. !leave gives it up";
        Connection[] players = [c];
        if (!alone && c.Team != 0)
        {
            if (!_teams.Leads(pid)) return "Only the leader of a group can sign up, for the whole group";
            players = [c, .. _teams.Mates(pid).Where(o => o != c)];
            if (players.Length != _teams.SizeOf(pid)) return "Everybody in your group has to be in the game";
            int most = mode.EachAlone ? mode.Most : mode.Size;
            if (players.Length > most) return $"{mode.Title} takes groups of {most} players at most";
        }
        if (players.FirstOrDefault(o => !Allowed(o, (o.Items?.Level ?? 0) >= mode.Level, "level too low for this game")) is { } low) return $"{mode.Title} needs level {mode.Level - Levels.First + 1}, {NameOf(low)} has not reached it";
        lock (_entrantGate)
        {
            if (players.FirstOrDefault(o => _entrants.Exists(e => e.Players.Contains(o)) || WaitingOf(o) is not null) is { } busy) return busy == c ? "You wait for a game already. !play off takes you off the list" : $"{NameOf(busy)} waits for a game already";
            _entrants.Add(new(mode, players, c.Team, words));
        }
        foreach (var o in players)
        {
            if (!mode.Own) _ = o.Send(CancellationToken.None, Finder.Began, mode.Id);
            if (mode.OnItsOwn && !MayFight(o)) _ = Tell(o, $"{mode.Title} begins as soon as {(o == c ? "you are" : NameOf(o) + " is")} out of fights, dungeons and films. !play off takes you off the list", CancellationToken.None);
            if (!mode.OnItsOwn) _ = Tell(o, $"You are on the list for {mode.Title}. It begins with {mode.Most} players, or with {Math.Max(mode.Least, 1)} once nobody new has come for {Modes.Rules.WaitSeconds} seconds", CancellationToken.None);
        }
        return null;
    }

    bool Withdraw(Connection c, string? why)
    {
        lock (_entrantGate)
        {
            if (EntrantOf(c) is not { } mine) return false;
            TakeOff(mine, mine.Players.Length > 1 ? why : null);
            return true;
        }
    }

    void TakeOff(Entrant e, string? why)
    {
        _entrants.Remove(e);
        foreach (var o in e.Players.Where(o => o.InWorld && o.Selected is not null))
        {
            if (!e.Mode.Own) _ = o.Send(CancellationToken.None, Finder.Ended, e.Mode.Id, 0L, 0L);
            if (why is not null) _ = Tell(o, why, CancellationToken.None);
        }
    }

    /// <summary>"!play", for every player: what there is, signing up and off. "now" does not wait for more.</summary>
    async Task<bool> PlayCommand(Connection c, string line, CancellationToken stop)
    {
        string[] words = line.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (words.Length == 0 || !words[0].Equals("!play", StringComparison.OrdinalIgnoreCase)) return false;
        if (!Allowed(c, c.Watch.Lines.Take(), "too many chat lines") || !c.InWorld || c.Selected is null) return true;
        static bool IsNow(string w) => w.Equals("now", StringComparison.OrdinalIgnoreCase);
        bool now = words.Skip(1).Any(IsNow);
        words = [.. words.Skip(1).Where(w => !IsNow(w))];
        string word = words.FirstOrDefault()?.ToLowerInvariant() ?? "";
        if (word is "off" or "leave") { await Tell(c, Withdraw(c, $"{NameOf(c)} has signed your group off") ? "You are off the list" : "You are on no list", stop); return true; }
        if (Modes.Of(word) is { } mode)
        {
            if (MayPlay(c, mode) && mode.Answers?.Invoke(words[1..]) is { } lines) { foreach (var answer in lines) await Tell(c, answer, stop); return true; }
            if ((!now || EntrantOf(c) is null) && SignUp(c, mode, alone: false, words[1..]) is { } why) { await Tell(c, why, stop); return true; }
            if (!now || mode.OnItsOwn) return true;
        }
        if (now)
        {
            if (EntrantOf(c) is not { } mine) { await Tell(c, "You are on no list", stop); return true; }
            lock (_entrantGate) _hurry.TryAdd(mine.Mode.Word, Environment.TickCount64);
            return true;
        }
        var open = Modes.All.Where(m => MayPlay(c, m)).ToArray();
        await Tell(c, open.Length == 0 ? "There are no small games on this server" : "!play WORD signs you up, or the whole group if you lead one. !play now does not wait for more, !play off takes you off the list", stop);
        foreach (var m in open)
        {
            int waiting;
            lock (_entrantGate) waiting = _entrants.Where(e => e.Mode == m).Sum(e => e.Players.Length);
            await Tell(c, $"{m.Word}: {m.Title}, {(m.Least == m.Most ? $"{m.Most}" : $"{m.Least} to {m.Most}")} players{(waiting > 0 ? $", {waiting} waiting" : "")}{(Modes.IsOpen(m) ? "" : ", closed to everybody else")}{(m.More == "" ? "" : ". " + m.More)}", stop);
        }
        return true;
    }

    // ---- putting a game together ----

    async Task RunContests(CancellationToken stop)
    {
        using var clock = new PeriodicTimer(TimeSpan.FromMilliseconds(100));
        long looked = 0;
        try
        {
            while (await clock.WaitForNextTickAsync(stop))
                try
                {
                    if (Environment.TickCount64 - looked >= 500 * ContestScale) { looked = Environment.TickCount64; CallTogether(); }
                    foreach (var m in _contests.Values)
                        try { await Proceed(m, stop); }
                        catch (Exception e) when (e is not OperationCanceledException)
                        {
                            Program.Log($"Small game {m.Id} ({m.Mode.Word}): {e}"); // a fault in one game must not stop the others
                            m.Tell("This game has a fault and ends here. Please tell the host");
                            await Close(m, stop);
                        }
                }
                catch (Exception e) when (e is not OperationCanceledException) { Program.Log("Small games: " + e); }
        }
        catch (OperationCanceledException) { }
    }

    /// <summary>Who plays in which team: the largest groups first, each where the most room is. A group that fits nowhere is parted.</summary>
    internal static int[] Seats(int[] groups, int teams, int size)
    {
        var free = Enumerable.Repeat(size, teams).ToArray();
        var of = new int[groups.Sum()];
        var first = groups.Select((_, i) => groups.Take(i).Sum()).ToArray();
        foreach (int g in Enumerable.Range(0, groups.Length).OrderByDescending(i => groups[i]))
            for (int i = 0, team = -1; i < groups[g]; i++)
            {
                if (team < 0 || free[team] == 0) team = Array.IndexOf(free, free.Max());
                free[team]--;
                of[first[g] + i] = team;
            }
        return of;
    }

    void CallTogether()
    {
        lock (_entrantGate)
        {
            foreach (string word in _hurry.Keys.Where(w => !_entrants.Exists(e => e.Mode.Word == w)).ToArray()) _hurry.Remove(word);
            if (_entrants.Count == 0) return;
            foreach (var e in _entrants.ToArray())
                if (e.Players.Any(o => o.Selected is not { } me || Player(Pid(me)) != o || o.Team != e.Team) || e.Team != 0 && e.Players.Length > 1 && _teams.SizeOf(Pid(e.Players[0].Selected!)) != e.Players.Length) TakeOff(e, "Your group has changed, so you are off the list");
            foreach (var e in _entrants.Where(e => e.Mode.OnItsOwn && e.Players.All(MayFight)).ToArray()) { TakeOff(e, null); Begin(e.Mode, [e.Players], e.Words); }
            foreach (var mode in _entrants.Select(e => e.Mode).Where(m => !m.OnItsOwn).Distinct().ToArray())
            {
                var chosen = new List<Entrant>();
                int sum = 0;
                foreach (var e in _entrants.Where(e => e.Mode == mode && e.Players.All(MayFight)))
                    if (sum + e.Players.Length <= mode.Most) { chosen.Add(e); sum += e.Players.Length; }
                if (sum < Math.Max(1, mode.Least)) continue;
                if (sum < mode.Most)
                    if (!_hurry.TryGetValue(mode.Word, out long said)) { if (Environment.TickCount64 - chosen.Max(e => e.Since) < Modes.Rules.WaitSeconds * 1000 * ContestScale) continue; }
                    else if (Environment.TickCount64 - said < HoldsOn && _entrants.Exists(e => e.Mode == mode && !e.Players.All(MayFight))) continue;
                _hurry.Remove(mode.Word);
                foreach (var e in chosen) TakeOff(e, null);
                Begin(mode, [.. chosen.Select(e => e.Players)]);
            }
        }
    }

    /// <summary>A game with these groups. Everybody hears of it a few seconds before it takes them away.</summary>
    Contest Begin(Modes.Mode mode, Connection[][] groups, string[]? words = null)
    {
        var play = mode.New();
        play.Chosen(words ?? []);
        int[] maps = mode.Maps;
        Connection[] all = [.. groups.SelectMany(g => g)];
        int[] teams = mode.EachAlone ? [.. Enumerable.Range(0, all.Length)] : Seats([.. groups.Select(g => g.Length)], mode.Teams, mode.Size);
        var m = new Contest(this, Interlocked.Increment(ref _lastContest), mode, maps.Length == 0 ? 0 : maps[Random.Shared.Next(maps.Length)], play, [.. all.Select((c, i) => new Contestant(Pid(c.Selected!), NameOf(c), teams[i]))])
            { Until = InContest(CalledBefore) };
        play.Of = m;
        _contests[m.Id] = m;
        foreach (var c in all)
        {
            c.Post(World.ScriptFrame, Pickle.Pack(World.InvokeClient, "ActivityHint", "ShowHint", mode.Title, "", 2L, 2500L, 1L, (long)CalledBefore));
            _ = Tell(c, $"{mode.Title} begins in a moment. Stay out of fights until then", CancellationToken.None);
        }
        return m;
    }

    async Task Enter(Contest m, CancellationToken stop)
    {
        foreach (var p in m.Players.Where(p => Player(p.Pid) is not { } c || !MayFight(c))) p.Gone = true;
        Contestant[] ready = [.. m.Players.Where(p => !p.Gone)];
        m.Copy = ready.Length < Math.Max(1, m.Mode.Least) ? null : m.Play.Open() ?? _instances.Open($"contest:{m.Id}", m.Play.Start(ready[0]) with { Map = m.Map }, 0, Config.Now.Dungeons.MostCopies, i => i.Contest = m);
        if (m.Copy is null)
        {
            _contests.TryRemove(m.Id, out _);
            foreach (var p in ready) if (Player(p.Pid) is { } c) await Tell(c, ready.Length < m.Mode.Least ? "Somebody could not come, so the game does not take place" : "Too many dungeons are open right now, please try again later", stop);
            return;
        }
        m.Copy.Contest = m;
        m.Map = m.Copy.Map;
        Connection[] all = [.. ready.Select(p => Player(p.Pid)).OfType<Connection>()];
        // One team against the server is one group, so that everybody can heal everybody
        if (m.Mode.Teams == 1 && all.Length > 1 && (all[0].Team == 0 || all.Any(c => c.Team != all[0].Team))) { foreach (var c in all) _teams.Exit(c); _teams.Gather(all); }
        (m.Step, m.Until) = (ContestStep.Gathering, Environment.TickCount64 + ArrivesWithin);
        Program.Log($"Small game {m.Id}: {m.Mode.Word} on map {m.Map} with {string.Join(", ", ready.Select(p => m.Mode.Teams > 1 && !m.Mode.EachAlone ? $"{p.Name} ({p.Team + 1})" : p.Name))}");
        foreach (var p in ready)
            if (Player(p.Pid) is { } c) Soon(c, () => MayFight(c) ? GoTo(c, m.Play.Start(p) with { Map = m.Map, Copy = m.Copy }, stop) : Task.CompletedTask);
    }

    // ---- a game ----

    async Task Proceed(Contest m, CancellationToken stop)
    {
        long now = Environment.TickCount64;
        if (m.Step == ContestStep.Called) { if (now >= m.Until) await Enter(m, stop); return; }
        foreach (var p in m.Players)
            if (p.There && !p.Gone && !(Player(p.Pid) is { } c && c.Place.Copy == m.Copy))
            {
                p.Gone = true;
                _fight.LeaveMatch(p.Pid);
                _fight.EndsGame(p.Pid);
                if (m.Step != ContestStep.Over) { m.Play.Left(p); m.Tell($"{p.Name} has left the game"); }
            }
            else if (!p.There && !p.Gone && m.At(p) is not null) { p.There = true; p.Shown = double.NaN; }
        if (m.Step != ContestStep.Gathering && m.There.Length == 0) { if (m.Step != ContestStep.Over) await EndContest(m, stop); await Close(m, stop); return; }

        switch (m.Step)
        {
            case ContestStep.Gathering:
                if (m.Players.Any(p => !p.There && !p.Gone) && now < m.Until) return;
                foreach (var p in m.Players.Where(p => !p.There)) p.Gone = true;
                if (m.There.Length < Math.Max(1, m.Mode.Least)) { m.Tell("Too few have come, so the game does not take place"); await Close(m, stop); return; }
                int wait = m.Play.Countdown;
                foreach (var p in m.There)
                    if (Player(p.Pid) is { } c)
                        await With(c, stop, () => // after everything else that an arrival brings
                        {
                            if (m.At(p) is null) return Task.CompletedTask;
                            _fight.Refresh(p.Pid);
                            if (!m.Play.Fights) return Task.CompletedTask;
                            _fight.Enrol(p.Pid, TeamFight(m), p.Team);
                            _fight.Spare(p.Pid, (int)(wait * 1000 * ContestScale)); // in place of the longer protection of an arrival
                            return Task.CompletedTask;
                        });
                foreach (var old in m._left) CloseCopy(old);
                m._left.Clear();
                m.Play.Prepare();
                m.Count();
                m.ShowBoard(started: false, over: false, (long)(wait * 1000 * ContestScale));
                m.CountDown(m.Mode.Title, wait);
                (m.Step, m.Until) = (ContestStep.Countdown, InContest(wait * 1000));
                break;
            case ContestStep.Countdown:
                if (now < m.Until) break;
                // Whoever has gone ahead begins where the others do
                foreach (var p in m.There) if (m.At(p) is { } at && m.Play.Start(p) is var from && Math.Pow(at.X - from.X, 2) + Math.Pow(at.Y - from.Y, 2) > HasLeft * HasLeft) m.Move(p, from);
                if (m.Began == 0) m.Began = now;
                (m.Step, m.Until) = (ContestStep.Running, now + (long)(m.Play.Seconds * 1000 * ContestScale));
                if (m.Play.Fights) _fight.RunMatch(TeamFight(m), true);
                m.ShowBoard(started: true, over: false, m.Until - now);
                m.Play.Begin();
                break;
            case ContestStep.Running:
                while (m.Step == ContestStep.Running && m.News.TryDequeue(out var news)) news();
                if (m.Step != ContestStep.Running) return;
                if (m.Play.RisesAfter > 0)
                    foreach (var p in m.Playing)
                        if (_fight.DeathOf(p.Pid) is null) p.Rises = 0;
                        else if (p.Rises == 0) p.Rises = InContest(m.Play.RisesAfter * 1000);
                        else if (now >= p.Rises) m.Renew(p);
                m.Play.Tick(now);
                if (m.Step == ContestStep.Running && (now >= m.Until || m.Play.IsDecided || m.Playing.Length == 0)) await EndContest(m, stop);
                break;
            case ContestStep.Over:
                if (now >= m.Until) { await Close(m, stop); return; }
                break;
        }
        m.Look(now);
        m.Count();
        if (m.NewValues() is { } values)
        {
            var frame = Pickle.Pack(SceneValues, m.Scene, values);
            foreach (var p in m.There) if (m.At(p) is not null) Player(p.Pid)?.Post(World.ScriptFrame, frame);
        }
    }
    /// <summary>How far from his start somebody may stand when the game begins.</summary>
    const double HasLeft = 1500;

    /// <summary>Who was how good, and what everybody gets for it.</summary>
    async Task EndContest(Contest m, CancellationToken stop)
    {
        if (m.Play.Fights) _fight.RunMatch(TeamFight(m), false);
        m.Play.End();
        Contestant[] order = [.. m.Play.Order()];
        m.Count();
        m.Halt(true);
        m.ShowBoard(started: true, over: true, (long)(LooksOn * ContestScale));
        (m.Step, m.Until) = (ContestStep.Over, InContest(LooksOn));
        string[] places = [.. order.Select((p, i) => $"{i + 1}. {p.Name}: {m.Play.Result(p)}")];
        Program.Log($"Small game {m.Id} ({m.Mode.Word}) is over: {string.Join(", ", places)}");
        for (int i = 0; i < order.Length; i++)
        {
            var (p, place) = (order[i], i + 1);
            if (m.At(p) is null || Player(p.Pid) is not { } c) continue;
            m.Hint(p, m.Mode.Teams == 1 ? "The game is over" : place == 1 ? "You have won!" : $"You are number {place}");
            foreach (string line in places) m.Tell(p, line);
            await With(c, stop, async () =>
            {
                if (c.Items is not { } bag || m.At(p) is null) return;
                bool given = false;
                foreach (var (tid, count) in m.Play.Prize(p, place).Concat(Modes.LeavesFor(place, p.Points, order.Length)).Concat(Modes.PrizesOf(m.Mode, place, p.Points)))
                    if (count > 0 && Items.Of(tid) is not null && Fitting(bag, tid, count) is > 0 and var fits) { bag.Give(tid, fits); given = true; }
                if (!given) return;
                Store(c, ItemKey, bag.Save());
                if (bag.Waiting > 0) await Tell(c, "Your bag is full. The prize waits until there is room.", stop);
                await ItemNews(c, stop);
            });
        }
    }

    /// <summary>Everybody goes back to where he came from, and the copy ends.</summary>
    async Task Close(Contest m, CancellationToken stop)
    {
        _contests.TryRemove(m.Id, out _);
        _fight.RunMatch(TeamFight(m), false);
        foreach (var p in m.Players)
        {
            _fight.LeaveMatch(p.Pid);
            _fight.EndsGame(p.Pid);
            if (Player(p.Pid) is not { } c) continue;
            await With(c, stop, async () =>
            {
                m.Unfollow(p);
                if (c.Place.Copy is not { } at || at.Contest != m || c.Selected is null) return;
                _fight.Refresh(p.Pid);
                await LeaveDungeon(c, stop);
            });
        }
        foreach (var old in m._left) CloseCopy(old);
        if (m.Copy is { } copy) CloseCopy(copy);
    }

    internal Contest? ContestForTest(long pid) => ContestOf(pid);
}
