using System.Collections.Concurrent;

namespace CloudriseReborn;

/// <summary>
/// The arena: who has signed up, the rounds of a match, who has won, and the way back. Players sign up in the client's own window for fights between players (addons/PVPEnter, modules/queue/queue,
/// the messages are those of <see cref="Finder"/>) or with !arena. Its rules and maps are in <see cref="Matches"/>, who may hit whom is in Fight.Matches.cs.
/// </summary>
sealed partial class Game
{
    internal enum MatchStep { Asking, Gathering, Countdown, Fighting, Pause, Over }

    /// <summary>Friends: how many came in one group, 1 for somebody who came alone.</summary>
    internal sealed class MatchPlayer(long pid, string name, int team, bool heals, int friends)
    {
        public readonly long Pid = pid;
        public readonly string Name = name;
        public readonly int Team = team, Friends = friends;
        public readonly bool Heals = heals;
        public int Victories, Falls;
        public bool Accepted, Refused, There, Gone;
    }

    /// <summary>A player or a group that has signed up, the leader first.</summary>
    internal sealed class Applicant(Matches.Search search, Connection[] players, long team)
    {
        public readonly Matches.Search Search = search;
        public readonly Connection[] Players = players;
        public readonly long Team = team, Since = Environment.TickCount64, Clock = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
    }

    internal sealed class ArenaMatch(int id, Matches.Search search, int map, Matches.Ground ground, MatchPlayer[] players, Applicant[] asked, bool practice)
    {
        public readonly int Id = id, Map = map;
        public readonly Matches.Search Search = search;
        public readonly Matches.Ground Ground = ground;
        public readonly MatchPlayer[] Players = players;
        public readonly Applicant[] Asked = asked;
        /// <summary>A group that fights among itself: nothing is written down, and nothing is given.</summary>
        public readonly bool Practice = practice;
        public readonly int[] Won = new int[2];
        public Instance? Copy;
        public MatchStep Step;
        public long Until;
        public int Round, Told;
        public MatchPlayer? Of(long pid) => Array.Find(Players, p => p.Pid == pid && !p.Gone);
    }

    /// <summary>The client accepts a found match by itself shortly before this time is over, and it shows no button to refuse it.</summary>
    const int AnswersWithin = 20_000;
    const int ArrivesWithin = 45_000, PauseAfterRound = 5_000, StayAfterMatch = 12_000;
    /// <summary>Tests do not want to wait.</summary>
    internal static double ArenaScale { get => OwnArenaScale.Now; set => OwnArenaScale.Now = value; }
    static readonly Setting<double> OwnArenaScale = new(1);

    readonly Lock _arenaGate = new();
    readonly List<Applicant> _arenaQueue = []; // in the order of signing up
    readonly HashSet<int> _arenaNow = [];      // searches that do not wait for more
    readonly ConcurrentDictionary<int, ArenaMatch> _matches = [];
    int _lastMatch, _arenaMap;

    Connection? Player(long pid) { lock (_world) return _online.GetValueOrDefault(pid); }
    static long Later(double milliseconds) => Environment.TickCount64 + (long)(milliseconds * ArenaScale);

    /// <summary>Whether somebody could go to the arena right now.</summary>
    bool MayFight(Connection c) => c.InWorld && c.Selected is { } me && c.Place.Copy is null && !Secluded.Is(c.Place.Map) && c.Lifting is null && c.Watching is null && c.Lesson is null && c.Casting is null
        && _fight.DeathOf(Pid(me)) is null && _fight.IsCalm(Pid(me));

    Applicant? WaitingOf(Connection c) { lock (_arenaGate) return _arenaQueue.Find(w => w.Players.Contains(c)); }
    ArenaMatch? MatchOf(long pid) => _matches.Values.FirstOrDefault(m => m.Of(pid) is not null);

    /// <summary>On arrival: the scores, that the client may open its window for fights between players, and that its buttons work at any time of the day.</summary>
    async Task SendArena(Connection c, CancellationToken stop)
    {
        if (!Matches.Rules.Enabled || Matches.Data.Searches.Length == 0 || c.Selected is not { } me) return;
        c.Post(World.SyncUpdate, World.Arena(Pid(me), Matches.Of(Matches.Small, Pid(me)).Score, Matches.Of(Matches.Large, Pid(me)).Score));
        if (Matches.Rules.AllDay) await c.Send(stop, SceneValues, c.Place.Scene, new LuaTable().Set(Matches.OpenAllDay, true));
    }

    // ---- signing up ----

    /// <summary>What the window for fights between players sends. False if this is about something else, like a dungeon.</summary>
    bool ArenaMessage(Connection c, int msg, object?[] a)
    {
        if (a.FirstOrDefault() is not long id || c.Selected is not { } me) return false;
        if (Modes.Of(id) is { } mode) return ModeMessage(c, mode, msg, a);
        if (Matches.SearchOf(id) is not { } search)
        {
            if (msg != Finder.Join || !Matches.Battlefields.Contains((int)id)) return false;
            _ = Tell(c, "This battlefield is not open yet. The arena for three against three and the one for five against five are", CancellationToken.None);
            return true;
        }
        switch (msg)
        {
            case Finder.Join when a.ElementAtOrDefault(1) is bool alone: if (SignUp(c, search, alone) is { } why) _ = Tell(c, why, CancellationToken.None); return true;
            case Finder.Cancel: SignOff(c, $"{NameOf(c)} has signed your group off from the arena"); return true;
            case Finder.Answer when a.ElementAtOrDefault(1) is long match && a.ElementAtOrDefault(2) is long yes and (Finder.Refuse or Finder.Accept): Answer(Pid(me), match, yes == Finder.Accept); return true;
            case Finder.Ask: Report(c, search); return true;
            case Finder.Roles: return true; // nobody is asked for a role here
            default: return false;
        }
    }

    /// <summary>Puts a player on the list, or his whole group. Returns why not.</summary>
    string? SignUp(Connection c, Matches.Search search, bool alone)
    {
        if (!Matches.Rules.Enabled) return "The arena is closed on this server";
        if (c.Place.Copy?.Match is not null) return "You are in a match. !leave gives it up";
        long pid = Pid(c.Selected!);
        Connection[] players = [c];
        if (alone) { if (c.Team != 0) return "You are in a group. Only its leader can sign up, for the whole group"; }
        else
        {
            if (!_teams.Leads(pid)) return "Only the leader of a group can sign up the whole group";
            players = [c, .. _teams.Mates(pid).Where(o => o != c)];
            if (players.Length != _teams.SizeOf(pid)) return "Everybody in your group has to be in the game";
            if (players.Length > (search.Id == Matches.Practice ? 2 : 1) * search.Size) return $"A team has {search.Size} players here, your group is larger";
        }
        if (players.FirstOrDefault(o => !Allowed(o, (o.Items?.Level ?? 0) >= search.Level, "level too low for the arena")) is { } low) return $"The arena needs level {search.Level - Levels.First + 1}, {NameOf(low)} has not reached it";
        lock (_arenaGate)
        {
            if (players.FirstOrDefault(o => WaitingOf(o) is not null || o.Selected is { } other && MatchOf(Pid(other)) is not null) is { } busy) { _ = busy == c ? Tell(c, "You wait for the arena already", CancellationToken.None) : c.Send(CancellationToken.None, Finder.Busy, Pid(busy.Selected!)); return null; }
            _arenaQueue.Add(new(search, players, c.Team));
            if (search.Id == Matches.Practice) _arenaNow.Add(search.Id);
        }
        foreach (var o in players) _ = o.Send(CancellationToken.None, Finder.Began, search.Id);
        return null;
    }

    bool SignOff(Connection c, string? why)
    {
        lock (_arenaGate)
        {
            if (WaitingOf(c) is not { } mine) return false;
            Drop(mine, mine.Players.Length > 1 ? why : null);
            return true;
        }
    }

    void Drop(Applicant w, string? why)
    {
        _arenaQueue.Remove(w);
        foreach (var o in w.Players.Where(o => o.InWorld && o.Selected is not null))
        {
            _ = o.Send(CancellationToken.None, Finder.Ended, w.Search.Id, 0L, 0L);
            if (why is not null) _ = Tell(o, why, CancellationToken.None);
        }
    }

    /// <summary>The client asks every 15 seconds while it shows that somebody waits. Without an answer it would show an old state for ever.</summary>
    void Report(Connection c, Matches.Search search)
    {
        long pid = Pid(c.Selected!);
        if (_matches.Values.FirstOrDefault(m => m.Step == MatchStep.Asking && m.Search == search && m.Of(pid) is not null) is { } m)
            _ = c.Send(CancellationToken.None, Finder.State, search.Id, 0L, true, 0L, About(m, m.Of(pid)!).Set("state", m.Of(pid)!.Accepted ? 3L : 1L).Set("timeout", DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() + Math.Max(0, m.Until - Environment.TickCount64)),
                m.Asked.First(w => w.Players.Contains(c)).Clock, m.Id, m.Players.Count(p => p.Accepted), m.Players.Length);
        else if (WaitingOf(c) is { } w && w.Search == search) _ = c.Send(CancellationToken.None, Finder.State, search.Id, 0L, true, 0L, new LuaTable().Set("state", 0L), w.Clock, null, null, null);
        else _ = c.Send(CancellationToken.None, Finder.State, search.Id, 0L, false);
    }

    /// <summary>"!arena", for every player: sign up or off for three against three. A leader signs up the whole group. "5" is the larger arena, "practice" lets a group fight among itself, "now" does not wait for more, "top" shows the best ones.</summary>
    async Task<bool> ArenaCommand(Connection c, string line, CancellationToken stop)
    {
        var w = line.ToLowerInvariant().Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (w[0] != "!arena") return false;
        if (c.Selected is not { } me || !c.InWorld || !Allowed(c, c.Watch.Lines.Take(), "too many chat lines")) return true;
        int kind = w.Contains("5") ? Matches.Large : w.Contains("practice") ? Matches.Practice : Matches.Small;
        if (w.Contains("top"))
        {
            var best = Matches.Best(kind == Matches.Large ? kind : Matches.Small, 10);
            await Tell(c, best.Length == 0 ? "Nobody has fought in this arena yet." : "The arena: " + string.Join(", ", best.Select((e, i) => $"{i + 1}. {e.Name} {e.Score} ({e.Won}:{e.Lost})")), stop);
            return true;
        }
        if (w is [_, "map", var number])
        {
            if (!c.Admin || !int.TryParse(number, out int map) || map != 0 && !Matches.IsArena(map)) { await Tell(c, "An administrator can choose the map: " + string.Join(", ", Matches.Grounds.Select(g => g.Small)) + ". 0 chooses one by chance again.", stop); return true; }
            _arenaMap = map;
            await Tell(c, map == 0 ? "The arena is chosen by chance again." : $"The next matches are on map {map}.", stop);
            return true;
        }
        if (w.Skip(1).Any(x => x is not ("3" or "5" or "practice" or "now" or "leave"))) { await Tell(c, "Use: !arena for three against three, !arena 5 for five against five, !arena practice for your own group, and add now to begin with fewer players. !arena again signs off, !arena top shows the best fighters", stop); return true; }
        bool now = w.Contains("now"), waits = WaitingOf(c) is not null;
        if (w.Contains("leave") || waits && !now)
        {
            await Tell(c, SignOff(c, $"{NameOf(c)} has signed your group off from the arena") ? "You are signed off from the arena." : "You have not signed up for the arena.", stop);
            return true;
        }
        if (Matches.SearchOf(kind) is not { } search) { await Tell(c, "The game has no arena on this server.", stop); return true; }
        if (!waits && SignUp(c, search, c.Team == 0) is { } why) { await Tell(c, why + ".", stop); return true; }
        if (WaitingOf(c) is not { } mine) return true; // it has begun already
        if (now) lock (_arenaGate) _arenaNow.Add(mine.Search.Id);
        int all;
        lock (_arenaGate) all = _arenaQueue.Where(q => q.Search == mine.Search).Sum(q => q.Players.Length);
        string news = c.Place.Copy is not null || Secluded.Is(c.Place.Map) ? "You wait for the arena, but nobody can call you from here. It begins once you are outside, in the open world or in a town."
            : mine.Search.Id == Matches.Practice ? "Your group fights among itself in a moment. Nothing is written down."
            : all == mine.Players.Length ? "You wait for the arena. It begins as soon as somebody else signs up." + (all > 1 ? " !arena practice now lets your own group fight among itself." : "")
            : $"{all} of {2 * mine.Search.Size} players wait for the arena. It begins in a moment even if nobody else comes, !arena now does not wait.";
        foreach (var o in mine.Players) await Tell(o, o == c || waits ? news : $"{NameOf(c)} has signed you up for the arena.", stop);
        return true;
    }

    // ---- putting a match together ----

    async Task RunMatches(CancellationToken stop)
    {
        using var clock = new PeriodicTimer(TimeSpan.FromMilliseconds(250));
        try
        {
            while (await clock.WaitForNextTickAsync(stop))
                try
                {
                    PairUp();
                    foreach (var m in _matches.Values) await Proceed(m, stop);
                }
                catch (Exception e) when (e is not OperationCanceledException) { Program.Log("Arena: " + e); }
        }
        catch (OperationCanceledException) { }
    }

    /// <summary>Begins a match once both teams are complete, or nobody new has come for a while.</summary>
    void PairUp()
    {
        lock (_arenaGate)
        {
            if (_arenaQueue.Count == 0) return;
            foreach (var w in _arenaQueue.ToArray())
                if (w.Players.Any(o => o.Selected is not { } me || Player(Pid(me)) != o || o.Team != w.Team) || w.Team != 0 && _teams.SizeOf(Pid(w.Players[0].Selected!)) != w.Players.Length) Drop(w, "The group has changed. You no longer wait for the arena");
            foreach (var search in Matches.Data.Searches)
            {
                var ready = _arenaQueue.Where(w => w.Search == search && w.Players.All(MayFight)).ToArray();
                var chosen = new List<Applicant>();
                int sum = 0, most = 2 * search.Size;
                foreach (var w in ready)
                    if (search.Id == Matches.Practice && chosen.Count > 0) break; // each group for itself
                    else if (sum + w.Players.Length <= most) { chosen.Add(w); sum += w.Players.Length; }
                if (sum < 2 || chosen.Count == 1 && search.Id != Matches.Practice) continue;
                if (sum < most && !_arenaNow.Contains(search.Id) && Environment.TickCount64 - chosen.Max(w => w.Since) < Matches.Rules.WaitSeconds * 1000 * ArenaScale) continue;
                _arenaNow.Remove(search.Id);
                foreach (var w in chosen) _arenaQueue.Remove(w);
                Propose(search, [.. chosen]);
            }
        }
    }

    void Propose(Matches.Search search, Applicant[] chosen)
    {
        bool Heals(Connection c) => c.Items is { } bag && Combat.RoleOf(bag.Vocation, WayOf(c)) == Combat.Healer;
        long Id(Connection c) => Pid(c.Selected!);
        bool practice = search.Id == Matches.Practice;
        Connection[] all = [.. chosen.SelectMany(w => w.Players)];
        // In practice the first half of a group fights against the second, as the client says
        var (red, blue) = practice ? ((long[])[.. all.Take((all.Length + 1) / 2).Select(Id)], (long[])[.. all.Skip((all.Length + 1) / 2).Select(Id)])
            : Matches.Split([.. chosen.SelectMany(w => w.Players.Select(c => new Matches.Candidate(Id(c), w.Team, Heals(c))))], Random.Shared);
        var open = Matches.Grounds.Select(g => (Ground: g, Map: search.Size > 3 ? g.Large : g.Small)).Where(g => search.Maps.Contains(g.Map) && Travel.Maps.ContainsKey(g.Map)).ToArray();
        if (open.Length == 0) { foreach (var w in chosen) Drop(w, "The game has no arena on this server"); return; }
        var place = open.FirstOrDefault(g => g.Ground == Matches.GroundOf(_arenaMap));
        if (place.Ground is null) place = open[Random.Shared.Next(open.Length)];
        var m = new ArenaMatch(++_lastMatch, search, place.Map, place.Ground, [.. chosen.SelectMany(w => w.Players.Select(c => new MatchPlayer(Id(c), NameOf(c), red.Contains(Id(c)) ? Matches.Red : Matches.Blue, Heals(c), w.Players.Length)))], chosen, practice)
            { Until = Later(AnswersWithin) };
        _matches[m.Id] = m;
        var sides = new[] { Matches.Red, Matches.Blue }.Select(t => Heads(m, all, t)).ToArray();
        // The window lists an arena by teams of players, and the loading screen shows who they are
        var teams = practice ? new LuaTable().Set("team1", Heads(m, all, -1)) : new LuaTable([.. new[] { red, blue }.Select(t => (object?)new LuaTable([.. t.Select(p => (object?)p)]))]);
        foreach (var c in all)
            _ = c.Send(CancellationToken.None, Finder.Matched, search.Id, m.Id, About(m, m.Of(Id(c))!), (long)Math.Max(1000, AnswersWithin * ArenaScale), teams,
                new LuaTable().Set("queue_id", search.Id).Set("scene_tid", m.Map).Set("team1", sides[0]).Set("team2", sides[1]));
    }

    static LuaTable About(ArenaMatch m, MatchPlayer p) => new LuaTable().Set("queue_id", m.Search.Id).Set("match_info", p.Heals ? "N" : "DPS");

    /// <summary>The faces of a team for the client, or of everybody.</summary>
    LuaTable Heads(ArenaMatch m, Connection[] all, int team)
    {
        var heads = new LuaTable();
        int place = 0;
        foreach (var c in all)
            if (c.Selected is { } a && m.Of(Pid(a)) is { } p && (team < 0 || p.Team == team))
                heads.Set(p.Pid, new LuaTable().Set("idx", ++place).Set("portrait", a["prop_sys_portrait"] as long? ?? 0L).Set("name", p.Name).Set("voc", a["prop_base_vocation"] as long? ?? 0L).Set("skill_mastery", (long)WayOf(c))
                    .Set("extra", new LuaTable().Set("bIsTank", false).Set("bIsHealer", p.Heals).Set("bIsDamager", !p.Heals)));
        return heads;
    }

    /// <summary>Somebody accepts or refuses a found match. What follows from it is up to <see cref="Proceed"/>.</summary>
    void Answer(long pid, long match, bool yes)
    {
        if (match is <= 0 or > int.MaxValue || !_matches.TryGetValue((int)match, out var m) || m.Step != MatchStep.Asking || m.Of(pid) is not { Accepted: false } p) return;
        (p.Accepted, p.Refused) = (yes, !yes);
        foreach (var o in m.Players) if (Player(o.Pid) is { } c) _ = c.Send(CancellationToken.None, Finder.Operated, m.Search.Id, pid, yes ? Finder.Accept : Finder.Refuse, m.Players.Count(x => x.Accepted), m.Players.Length);
    }

    /// <summary>The match does not come about. Whoever is to blame is off the list, the others keep their place on it.</summary>
    void Undo(ArenaMatch m)
    {
        _matches.TryRemove(m.Id, out _);
        lock (_arenaGate)
            foreach (var w in m.Asked.Reverse())
            {
                foreach (var c in w.Players.Where(c => c.InWorld)) _ = c.Send(CancellationToken.None, Finder.MatchOver, m.Search.Id, 0L, 0L);
                if (w.Players.Any(c => c.Selected is not { } me || m.Of(Pid(me)) is not { Refused: false } || !MayFight(c))) { Drop(w, "Somebody of your side could not come. You no longer wait for the arena"); continue; }
                _arenaQueue.Insert(0, w);
                foreach (var c in w.Players) { _ = c.Send(CancellationToken.None, Finder.Began, m.Search.Id); _ = Tell(c, "Somebody could not come. You go on waiting for the arena", CancellationToken.None); }
            }
    }

    /// <summary>Everybody goes into a copy of the arena.</summary>
    async Task Enter(ArenaMatch m, CancellationToken stop)
    {
        m.Copy = _instances.Open($"match:{m.Id}", m.Ground.At(m.Map, Matches.Red), 0, Config.Now.Dungeons.MostCopies, i => i.Match = m);
        Connection[] ready = [.. m.Players.Select(p => Player(p.Pid)).OfType<Connection>()];
        if (m.Copy is null)
        {
            foreach (var c in ready) await Tell(c, "Too many dungeons are open right now, please try again later.", stop);
            foreach (var p in m.Players) p.Refused = true;
            Undo(m);
            return;
        }
        // Opponents cannot be in one group: the client takes everybody of the own group for a friend. Each team has a group of its own for the match.
        foreach (var c in ready) _teams.Exit(c);
        foreach (int team in new[] { Matches.Red, Matches.Blue }) _teams.Gather([.. ready.Where(c => c.Selected is { } me && m.Of(Pid(me))?.Team == team)]);
        (m.Step, m.Until) = (MatchStep.Gathering, Environment.TickCount64 + ArrivesWithin);
        Program.Log($"Arena: match {m.Id} on map {m.Map}, {string.Join(", ", m.Players.Select(p => $"{p.Name} {Matches.NameOf(p.Team)}"))}{(m.Practice ? ", practice" : "")}");
        foreach (var c in ready)
            await With(c, stop, async () =>
            {
                if (c.Selected is not { } me || m.Of(Pid(me)) is not { } player || !MayFight(c)) return;
                await c.Send(stop, Finder.State, m.Search.Id, 0L, false); // the sign at the small map would stay, see Finder
                await Tell(c, $"Arena: you fight for {Matches.NameOf(player.Team)} with {string.Join(", ", m.Players.Where(p => p.Team == player.Team && p != player).Select(p => p.Name).DefaultIfEmpty("nobody else"))}, against {string.Join(", ", m.Players.Where(p => p.Team != player.Team).Select(p => p.Name))}.", stop);
                await GoTo(c, StartOf(m, player), stop);
            });
    }

    // ---- a match ----

    /// <summary>Where somebody begins a round: the end of his team, one beside the other.</summary>
    static Place StartOf(ArenaMatch m, MatchPlayer p)
    {
        var at = m.Ground.At(m.Map, p.Team) with { Copy = m.Copy };
        int seat = Array.IndexOf([.. m.Players.Where(o => o.Team == p.Team)], p);
        double aside = (seat + 1) / 2 * 150 * (seat % 2 == 0 ? 1 : -1), turn = (at.Face + 90) * Math.PI / 180;
        return at with { X = at.X + aside * Math.Cos(turn), Y = at.Y + aside * Math.Sin(turn) };
    }

    bool IsIn(ArenaMatch m, MatchPlayer p) => !p.Gone && Player(p.Pid) is { InWorld: true } c && c.Place.Copy == m.Copy;

    void TellMatch(ArenaMatch m, string text, bool big = true)
    {
        foreach (var p in m.Players)
            if (!p.Gone && Player(p.Pid) is { } c && c.Place.Copy == m.Copy)
            {
                if (big) HintTo(p.Pid, text);
                _ = Tell(c, text, CancellationToken.None);
            }
    }

    /// <summary>Four times a second: what comes next in a match.</summary>
    async Task Proceed(ArenaMatch m, CancellationToken stop)
    {
        var rules = Matches.Rules;
        long now = Environment.TickCount64;
        if (m.Step == MatchStep.Asking)
        {
            bool over = now >= m.Until;
            if (m.Players.Any(p => p.Refused || Player(p.Pid) is not { } c || over && !MayFight(c))) Undo(m);
            else if (over || m.Players.All(p => p.Accepted && MayFight(Player(p.Pid)!))) await Enter(m, stop);
            return;
        }
        foreach (var p in m.Players)
            if (p.There && !p.Gone && !(Player(p.Pid) is { } c && c.Place.Copy == m.Copy))
            {
                p.Gone = true;
                _fight.LeaveMatch(p.Pid);
                if (m.Step != MatchStep.Over) TellMatch(m, $"{p.Name} has left the arena.", false);
            }
            else if (!p.There && IsIn(m, p)) p.There = true;
        bool empty = m.Players.All(p => p.Gone), deserted = new[] { Matches.Red, Matches.Blue }.Any(t => m.Players.Where(p => p.Team == t).All(p => p.Gone));
        if (empty && m.Step != MatchStep.Gathering) { if (m.Step != MatchStep.Over) await EndMatch(m, stop); await Close(m, stop); return; }
        if (m.Step is MatchStep.Countdown && m.Until - now is > 0 and <= 5000 and var left && (int)Math.Ceiling(left / 1000.0) is var second && second != m.Told) { m.Told = second; foreach (var p in m.Players) if (IsIn(m, p)) HintTo(p.Pid, $"{second}"); }

        switch (m.Step)
        {
            case MatchStep.Gathering:
                if (m.Players.Any(p => !p.There) && now < m.Until) return;
                foreach (var p in m.Players.Where(p => !p.There)) p.Gone = true;
                await BeginRound(m, stop);
                break;
            case MatchStep.Countdown:
                if (now < m.Until && !deserted) return;
                _fight.RunMatch(m.Id, true);
                TellMatch(m, "Fight!");
                (m.Step, m.Until) = (MatchStep.Fighting, now + rules.RoundSeconds * 1000);
                break;
            case MatchStep.Fighting:
            {
                int Standing(int team) => m.Players.Count(p => p.Team == team && IsIn(m, p) && _fight.DeathOf(p.Pid) is null);
                double Health(int team) => m.Players.Where(p => p.Team == team && IsIn(m, p)).Sum(p => _fight.LifeOf(p.Pid));
                var (red, blue) = (Standing(Matches.Red), Standing(Matches.Blue));
                if (red > 0 && blue > 0 && now < m.Until) return;
                int winner = red != blue ? red > blue ? Matches.Red : Matches.Blue : red == 0 || Math.Abs(Health(Matches.Red) - Health(Matches.Blue)) < 0.01 ? -1 : Health(Matches.Red) > Health(Matches.Blue) ? Matches.Red : Matches.Blue;
                _fight.RunMatch(m.Id, false);
                if (winner >= 0) m.Won[winner]++;
                TellMatch(m, winner < 0 ? $"Round {m.Round}: nobody has won. {m.Won[0]}:{m.Won[1]}" : $"Round {m.Round}: {Matches.NameOf(winner)} has won. {m.Won[0]}:{m.Won[1]}");
                (m.Step, m.Until) = (MatchStep.Pause, Later(PauseAfterRound));
                break;
            }
            case MatchStep.Pause:
                if (now < m.Until) return;
                if (deserted || m.Won.Max() >= rules.Rounds || m.Round >= 2 * rules.Rounds + 1) await EndMatch(m, stop); else await SetBack(m, stop);
                break;
            case MatchStep.Over:
                if (now >= m.Until) await Close(m, stop);
                break;
        }
    }

    /// <summary>Everybody goes back to where his team begins. Whoever is too far away for a shove loads the map once more, and the next round waits for him.</summary>
    async Task SetBack(ArenaMatch m, CancellationToken stop)
    {
        foreach (var p in m.Players)
        {
            if (Player(p.Pid) is not { } c || !IsIn(m, p)) continue;
            await With(c, stop, async () =>
            {
                if (!IsIn(m, p)) return;
                _fight.Refresh(p.Pid);
                await LiftTo(c, StartOf(m, p), stop, quick: true);
                if (!c.InWorld) p.There = false;
            });
        }
        (m.Step, m.Until) = (MatchStep.Gathering, Environment.TickCount64 + ArrivesWithin);
    }

    async Task BeginRound(ArenaMatch m, CancellationToken stop)
    {
        int wait = (int)(Matches.Rules.CountdownSeconds * 1000 * ArenaScale);
        m.Round++;
        m.Told = 0;
        foreach (var p in m.Players)
        {
            if (Player(p.Pid) is not { } c || !IsIn(m, p)) continue;
            await With(c, stop, async () =>
            {
                if (!IsIn(m, p)) return;
                _fight.Refresh(p.Pid);
                _fight.Enrol(p.Pid, m.Id, p.Team);
                _fight.Spare(p.Pid, wait);
            });
        }
        _fight.RunMatch(m.Id, false); // shows the teams, nobody can hit anybody yet
        TellMatch(m, $"Round {m.Round} begins in {Matches.Rules.CountdownSeconds} seconds");
        (m.Step, m.Until) = (MatchStep.Countdown, Environment.TickCount64 + wait);
    }

    async Task EndMatch(ArenaMatch m, CancellationToken stop)
    {
        // Whoever is left alone on the field has won, whatever the rounds say
        bool redLeft = m.Players.Any(p => p.Team == Matches.Red && !p.Gone), blueLeft = m.Players.Any(p => p.Team == Matches.Blue && !p.Gone);
        int winner = redLeft != blueLeft ? redLeft ? Matches.Red : Matches.Blue : m.Won[0] == m.Won[1] ? -1 : m.Won[0] > m.Won[1] ? Matches.Red : Matches.Blue;
        int search = m.Search.Id;
        var before = m.Players.ToDictionary(p => p.Pid, p => Matches.Of(search, p.Pid).Score);
        GuildMatch(m, winner);
        if (!m.Practice) Matches.Count(search, [.. m.Players.Select(p => (p.Pid, p.Name, p.Team, p.Heals))], winner);
        TellMatch(m, winner < 0 ? $"The match ends {m.Won[0]}:{m.Won[1]}, nobody has won." : $"{Matches.NameOf(winner)} wins the match {m.Won[winner]}:{m.Won[1 - winner]}!");
        TellMatch(m, string.Join(", ", m.Players.OrderByDescending(p => p.Victories).Select(p => $"{p.Name} ({Matches.NameOf(p.Team)}) {p.Victories} defeated, {p.Falls} times fallen")), false);
        Program.Log($"Arena: match {m.Id} is over, {(winner < 0 ? "nobody" : Matches.NameOf(winner))} has won {m.Won[0]}:{m.Won[1]}");
        foreach (var p in m.Practice ? [] : m.Players)
        {
            if (Player(p.Pid) is not { } c || !IsIn(m, p)) continue;
            await With(c, stop, async () =>
            {
                if (c.Items is not { } bag || !IsIn(m, p)) return;
                var (given, more) = Prize(bag, search, before[p.Pid], winner == p.Team, p.Friends, DateTime.Now);
                foreach (var (tid, count) in given) bag.Give(tid, count);
                if (given.Count > 0) { Store(c, ItemKey, bag.Save()); await ItemNews(c, stop); }
                var own = Matches.Of(search, p.Pid, p.Name);
                c.Post(World.SyncUpdate, World.Arena(p.Pid, Matches.Of(Matches.Small, p.Pid).Score, Matches.Of(Matches.Large, p.Pid).Score));
                await Tell(c, $"Your arena: score {own.Score} ({(own.Score >= before[p.Pid] ? "+" : "")}{own.Score - before[p.Pid]}), {own.Won} victories, {own.Lost} defeats.{more}", stop);
            });
        }
        (m.Step, m.Until) = (MatchStep.Over, Later(StayAfterMatch));
    }

    /// <summary>What a match gives, as the window of the client says: hearts and halves of tokens for everybody, seals for a victory, more of them for friends three times a day, up to the most of the week.</summary>
    internal static (List<(int Tid, int Count)> Given, string More) Prize(Bag bag, int search, int score, bool won, int friends, DateTime now)
    {
        var given = new List<(int, int)>();
        void Add(int tid, int count) { if (count > 0 && Items.Of(tid) is not null && Fitting(bag, tid, count) is > 0 and var fits) given.Add((tid, fits)); }
        Add(Matches.Heart, Matches.Hearts);
        Add(Matches.HalfToken, Matches.HalfTokens);
        if (!won || Matches.StepOf(search, score) is not { } step) return (given, "");
        long week = Loot.Period(3, now), day = Loot.Period(1, now), had = bag.SealsWon(search, week);
        double factor = Matches.Rules.Seals;
        int seals = step.Seals;
        if (Matches.ForFriends(friends) is > 0 and var extra && bag.WonWithFriends(search, day) < Matches.FriendsADay) { seals += extra; bag.WinWithFriends(search, day); }
        seals = (int)Math.Clamp(step.MostSeals * factor - had, 0, Math.Round(seals * factor));
        if (seals == 0) return (given, " You have all the seals this week can give.");
        Add(Matches.Seal, seals);
        bag.WinSeals(search, week, seals);
        return (given, $" {seals} seals of the arena, {had + seals} of {step.MostSeals * factor:0} this week. Zhong Zu on Cloudrise sells equipment against players for them.");
    }

    /// <summary>Everybody goes back to where he came from, and the copy ends.</summary>
    async Task Close(ArenaMatch m, CancellationToken stop)
    {
        _fight.RunMatch(m.Id, false);
        foreach (var p in m.Players)
        {
            _fight.LeaveMatch(p.Pid);
            if (p.Gone || Player(p.Pid) is not { } c) continue;
            await With(c, stop, async () =>
            {
                if (c.Place.Copy != m.Copy || c.Selected is null) return;
                _fight.Refresh(p.Pid);
                _teams.Exit(c);
                await LeaveDungeon(c, stop);
            });
        }
        _matches.TryRemove(m.Id, out _);
        if (m.Copy is { } copy) _instances.Close(copy);
    }

    /// <summary>Somebody has fallen in a match to one of the other team. The client shows both faces to whoever sees the two.</summary>
    void NoteDefeat(ArenaMatch m, Connection loser, Connection winner)
    {
        var (who, by) = (Pid(loser.Selected!), Pid(winner.Selected!));
        if (m.Of(who) is { } fallen) fallen.Falls++;
        if (m.Of(by) is { } victor) victor.Victories++;
        foreach (var p in m.Players)
        {
            if (_online.GetValueOrDefault(p.Pid) is not { } there || there.Place.Copy != m.Copy) continue;
            _ = Tell(there, $"{NameOf(winner)} has defeated {NameOf(loser)}.", CancellationToken.None);
            if (new[] { loser, winner }.All(o => o == there || o.Place.Copy == m.Copy && Math.Abs(o.Place.X - there.Place.X) + Math.Abs(o.Place.Y - there.Place.Y) < SeenBoth)) _ = there.Send(CancellationToken.None, World.InvokeClient, "PVPCountHint", "GetUI", by, who);
        }
    }
    /// <summary>The client takes the faces from the figures themselves, so both have to be close.</summary>
    const double SeenBoth = 5000;

    internal bool GatherForTest(params long[] pids) => _teams.Gather([.. pids.Select(Player).OfType<Connection>()]);
    internal ArenaMatch? MatchForTest(long pid) => _matches.Values.FirstOrDefault(m => m.Step != MatchStep.Asking && m.Of(pid) is not null);
}
