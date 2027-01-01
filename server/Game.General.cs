using System.Collections.Concurrent;

namespace CloudriseReborn;

/// <summary>The functions of the General page at work, see <see cref="General"/>.</summary>
sealed partial class Game
{
    const string JourneyScript = "scripts/collection/map_transport.lua";
    const int PoseMode = 58; // from the client: whether it changes the pose by itself again
    /// <summary>How long a way stays open is our choice, the two minutes of the chest and both casts stand in the table.</summary>
    const int WayStays = 120_000, ChestStays = 120_000, ChestCast = 5_000, CallCast = 10_000;
    const double CalledAhead = 250, BackAside = 350;

    /// <summary>A way or a chest somebody has called. Team: the group that may use it too. To: where it leads. Home: whose plot that is. Guild: whose chest it is.</summary>
    sealed record Called(Quests.Npc Npc, Place At, long Owner, int Function, long Until)
    {
        public long Team { get; init; }
        public long Guild { get; init; }
        public Place? To { get; init; }
        public (int Planet, int Island)? Home { get; init; }
    }
    readonly ConcurrentDictionary<long, Called> _called = [];
    long _lastCalled;

    /// <summary>Where somebody has gone through such a way, and where he arrived: from there it leads back. Lasts: as often as he likes.</summary>
    public sealed record WayBack(Place To, Place From, bool Lasts);

    /// <summary>What the character can use by now. How the talismans were given out is not in the client, so everybody has the one of the class, and whoever has a home those that lead there.</summary>
    IEnumerable<int> FunctionsOf(Connection c)
    {
        if (c.Items is not { } bag || c.Selected is null) yield break;
        long pid = Pid(c.Selected);
        yield return General.Pose;
        if (bag.Level >= General.SitLevel) yield return General.Sit;
        if (General.TalismanOf(bag.Vocation) is > 0 and var talisman) yield return talisman;
        if (bag.Level >= General.JourneyLevel) yield return General.Journey;
        if (_homes.Of(c.Account) is { Stands: true }) { yield return General.Home; yield return General.Mark; }
        if (_guilds.Has(pid, GuildRules.CallsChest)) yield return General.Chest;
        if (_guilds.Has(pid, GuildRules.CallsMembers)) yield return General.Call;
    }

    /// <summary>The rows for the list of the collections, which the client gets on every map.</summary>
    IEnumerable<object?> Functions(Connection c)
    {
        c.Functions = [.. FunctionsOf(c)];
        return c.Functions.Select(id => (object?)new LuaTable((long)id, Owned()));
    }

    /// <summary>A level, a home or a talent of the guild brings new ones. One that is gone stays in the window until the next map, the client has no message for that.</summary>
    async Task WatchFunctions(Connection c, CancellationToken stop)
    {
        foreach (int id in FunctionsOf(c).Except(c.Functions).ToArray())
        {
            c.Functions = [.. c.Functions, id];
            await c.Send(stop, CollectionNew, id, Owned(), 0);
        }
    }

    async Task ArriveWithFunctions(Connection c, CancellationToken stop)
    {
        await c.Send(stop, CustomValues, Pid(c.Selected!), General.OpenMaps(), false, new LuaTable());
        foreach (var it in _called.Values) if (IsFor(c, it)) Present(c, it.Npc);
        if (DoorBack(c) is { } door) Present(c, door);
    }

    /// <summary>A function of the General page was pressed. False if the number is none.</summary>
    async Task<bool> UseFunction(Connection c, int id, CancellationToken stop)
    {
        if (!General.Knows(id)) return false;
        long pid = Pid(c.Selected!);
        if (!Allowed(c, c.Watch.Casts.Take(), "too many skills at once")) return true;
        if (!FunctionsOf(c).Contains(id)) { await Tell(c, "You cannot use this function right now.", stop); return true; }
        if (_fight.DeathOf(pid) is not null || c.Lifting is not null || c.Watching is not null) return true;
        if (_cooldowns.Rests(pid, id, RestOf(c, id))) { c.Log($"Function {id} still rests"); return true; }
        switch (id)
        {
            case General.Sit: await SitOrRise(c, stop); return true;
            case General.Pose: NextPose(c); break;
            case General.Journey: // rests once the player has chosen a map, see JourneyButton
                await c.Send(stop, World.InvokeClient, "Map", "OpenMap", 1L);
                return true;
            case General.Home or General.Mark when _homes.Of(c.Account) is { Stands: true } home:
                OpenWay(c, id, HomeRules.OnIsland(home.Island), (home.Planet, home.Island), "L(\"仙府\")");
                break;
            case General.Chest: await CallChest(c, stop); return true;
            case General.Call: await CallMembers(c, stop); return true;
            default:
                int school = General.SchoolOf(c.Items!.Vocation);
                if (!Travel.Stations.TryGetValue(school, out var goal)) { await Tell(c, "No travel point of your class is known.", stop); return true; }
                OpenWay(c, id, goal.Place, null, Travel.SpotOf(school)[0] is { Length: > 0 } spot ? $"L(\"{spot}\")" : Travel.Maps[goal.Map].Name);
                break;
        }
        await Rest(c, id, stop);
        return true;
    }

    Items.Pause RestOf(Connection c, int id) => new(General.RestOf(id, _guilds.Has(Pid(c.Selected!), GuildRules.FasterTalismans)), []);

    async Task Rest(Connection c, int id, CancellationToken stop)
    {
        foreach (var m in _cooldowns.Used(Pid(c.Selected!), id, RestOf(c, id))) await c.Send(stop, (int)m[0]!, m[1..]);
    }

    // ---- sitting down and another pose ----

    async Task SitOrRise(Connection c, CancellationToken stop)
    {
        long pid = Pid(c.Selected!);
        bool sits = _fight.Carries(pid, General.Sitting);
        if (!_fight.HasProgram(General.SitDown)) { await Tell(c, "Sitting down needs the programs of the client (skillPrograms).", stop); return; }
        if (!sits && _fight.IsFighting(pid)) { await Hint(c, "当前状态下不能打坐", stop); return; }
        await Use(c, World.Cast.Asked(sits ? General.GetUp : General.SitDown, 0, null, c.Place, null, (ushort)Random.Shared.Next(1, 10001)), null, true, stop);
    }

    /// <summary>As in scripts/emotionaction/switch_idle_anim: during a gesture, such as sitting on the ground, the next variant of it, otherwise the next pose for standing.</summary>
    void NextPose(Connection c)
    {
        long pid = Pid(c.Selected!);
        bool acts = _fight.Carries(pid, Gestures.Buff);
        long stamp = acts ? ++c.ActStamp : c.PoseStamp = General.PoseAfter(c.PoseStamp, DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
        if (c.PoseMode == 2) c.PoseMode = 1;
        ShowAround(pid, World.Posed(pid, acts, stamp, c.PoseMode));
    }

    void ShowAround(long pid, byte[] frame)
    {
        lock (_world) foreach (var o in Viewers(pid)) o.Post(World.SyncUpdate, frame);
    }

    // ---- ways ----

    static float[] PlaceNear(Place at, double far, double turn = 0)
    {
        double angle = (at.Face + turn) * Math.PI / 180, x = at.X + far * Math.Cos(angle), y = at.Y + far * Math.Sin(angle), z = Floor.At(at.Map, x, y, at.Z);
        bool level = Math.Abs(z - at.Z) < 200; // not below a bridge or up on a wall
        return [(float)(level ? x : at.X), (float)(level ? y : at.Y), (float)(level ? z : at.Z), (float)((at.Face + 180) % 360)];
    }

    void OpenWay(Connection c, int id, Place to, (int, int)? home, string name)
    {
        long pid = Pid(c.Selected!);
        CloseCalledBy(pid, General.Chest);
        var door = Dungeons.PortalAt(General.UidOf(Interlocked.Increment(ref _lastCalled)), PlaceNear(c.Place, CalledAhead), false, name);
        PutCalled(new(door, c.Place, pid, id, Environment.TickCount64 + WayStays) { Team = c.Team, To = to, Home = home });
        c.Log($"Function {id} opens a way to map {to.Map}");
    }

    void PutCalled(Called it)
    {
        _called[it.Npc.Uid] = it;
        foreach (var o in OnScene(it.At.Scene)) if (o.InWorld && IsFor(o, it)) Present(o, it.Npc);
    }

    /// <summary>A way is for whoever opened it and the group, a chest for the guild.</summary>
    static bool IsFor(Connection c, Called it) => c.Selected is { } me && c.Place.Scene == it.At.Scene
        && (it.Guild != 0 ? c.Guild.Badge.Id == it.Guild : Pid(me) == it.Owner || it.Team != 0 && c.Team == it.Team);

    void CloseCalled(Called it)
    {
        if (!_called.TryRemove(it.Npc.Uid, out _)) return;
        foreach (var o in OnScene(it.At.Scene)) if (o.Hide(it.Npc.Uid)) o.Post(World.SyncLeave, World.Leave([it.Npc.Uid]));
    }

    /// <summary>A way goes with the one who opened it. The chest stays.</summary>
    void CloseCalledBy(long pid, int except = 0) { foreach (var it in _called.Values) if (it.Owner == pid && it.Function != except) CloseCalled(it); }

    void CloseOldCalled() { foreach (var it in _called.Values) if (Environment.TickCount64 >= it.Until) CloseCalled(it); }

    /// <summary>Beside the place where somebody arrived through such a way one leads back. In the own home that is the portal which is there anyway.</summary>
    static Quests.Npc? DoorBack(Connection c) => c.Back is not { } back || back.From.Map != c.Place.Map || back.From.Map == HomeRules.Map || c.Place.Copy is not null ? null
        : Dungeons.PortalAt(General.BackUid, PlaceNear(back.From, BackAside, 90), false, Travel.Maps.GetValueOrDefault(back.To.Map)?.Name);

    /// <summary>The player clicks something that was called. False if it is nothing of that kind.</summary>
    async Task<bool> CalledTalk(Connection c, long uid, CancellationToken stop)
    {
        if (!General.IsCalled(uid)) return false;
        if (_fight.DeathOf(Pid(c.Selected!)) is not null || c.Lifting is not null) return true;
        if (uid == General.BackUid)
        {
            if (DoorBack(c) is { } door && Allowed(c, IsNear(c.Place, door), "portal too far away")) await GoBack(c, stop);
            return true;
        }
        if (!_called.TryGetValue(uid, out var it) || !IsFor(c, it) || !Allowed(c, IsNear(c.Place, it.Npc), "portal too far away")) return true;
        if (it.To is not { } to) { _guilds.OpenBank(c, uid); return true; }
        var back = new WayBack(LastingPlace(c), to, it.Function == General.Mark);
        if (it.Home is not var (planet, island)) await GoTo(c, to, stop);
        else if (!await GoHome(c, planet, island, stop, outOfDungeon: true)) return true;
        c.Back = back;
        return true;
    }

    async Task GoBack(Connection c, CancellationToken stop)
    {
        if (c.Back is not { } back) return;
        if (!back.Lasts) c.Back = null;
        c.Log($"Goes back to map {back.To.Map}, where the talisman was used");
        await GoTo(c, back.To, stop);
    }

    // ---- the journey ----

    /// <summary>A click on a map of the world while the map window is in its travel mode, or on one in the window for quick searching: map, word of a place, name of that place, and whether to use one of the free journeys of the day.</summary>
    async Task<bool> JourneyButton(Connection c, object?[] v, CancellationToken stop)
    {
        if (v is not [long map and > 0 and <= int.MaxValue, ..]) return false;
        long pid = Pid(c.Selected!);
        if (!FunctionsOf(c).Contains(General.Journey)) { await Tell(c, "You cannot use this function right now.", stop); return true; }
        if (_fight.DeathOf(pid) is not null || c.Lifting is not null || c.Watching is not null) return true;
        if (_cooldowns.Rests(pid, General.Journey, RestOf(c, General.Journey))) { await Hint(c, "物品冷却中", stop); return true; }
        if (General.GoalOf((int)map, v.ElementAtOrDefault(1) as string) is not { } goal) { await Tell(c, "No travel point is known on this map.", stop); return true; }
        await Rest(c, General.Journey, stop);
        await c.Send(stop, World.InvokeClient, "Map", "CloseMap");
        c.Log($"Journey to map {map}");
        EndTrip(c);
        await GoTo(c, goal.Place, stop);
        return true;
    }

    // ---- with the guild ----

    async Task CallChest(Connection c, CancellationToken stop)
    {
        long guild = c.Guild.Badge.Id;
        if (Shops.ChestOfGuilds is not { } looks || guild == 0) return;
        await Cast(c, ChestCast, "Calling the guild chest", async () =>
        {
            long pid = Pid(c.Selected!);
            foreach (var old in _called.Values) if (old.Owner == pid && old.Function == General.Chest) CloseCalled(old);
            var at = PlaceNear(c.Place, CalledAhead);
            PutCalled(new(looks with { Uid = General.UidOf(Interlocked.Increment(ref _lastCalled)), X = at[0], Y = at[1], Z = at[2], Face = at[3] }, c.Place, pid, General.Chest, Environment.TickCount64 + ChestStays) { Guild = guild });
            await Rest(c, General.Chest, CancellationToken.None);
            return true;
        }, stop);
    }

    /// <summary>The chest of the guild stands on some maps, and where a member has called it.</summary>
    bool AtGuildChest(Connection c) => Shops.AtGuildBank(c.Place) || _called.Values.Any(it => it.Guild != 0 && IsFor(c, it) && IsNear(c.Place, it.Npc));

    async Task CallMembers(Connection c, CancellationToken stop)
    {
        if (c.Place.Copy is not null || Secluded.Is(c.Place.Map)) { await Tell(c, "Nobody can be called to this place.", stop); return; }
        Connection[] Mates() => c.Guild.Badge.Id == 0 || c.Team == 0 ? [] : [.. SignedIn().Where(o => o != c && o.InWorld && o.Team == c.Team && o.Guild.Badge.Id == c.Guild.Badge.Id)];
        if (Mates().Length == 0) { await Tell(c, "Nobody of your guild is in your group.", stop); return; }
        await Cast(c, CallCast, "Calling the guild", async () =>
        {
            var to = c.Place;
            // Not waited for: two who call each other would wait for one another
            foreach (var o in Mates()) _ = With(o, CancellationToken.None, () => o.InWorld && o.Place.Copy is null ? Offer(o, CalledByMate, to, CancellationToken.None) : Task.CompletedTask);
            await Rest(c, General.Call, CancellationToken.None);
            return true;
        }, stop);
    }
}
