namespace CloudriseReborn;

/// <summary>Choosing one of the two sides, leaving it again and switching the fight on, see <see cref="Sides"/>. The fight itself is in Fight.Sides.cs.</summary>
sealed partial class Game
{
    /// <summary>What the window for the choice calls (addons/CampChange). The guide of the activities opens it as well.</summary>
    async Task<bool> SideButton(Connection c, string what, object?[] values, CancellationToken stop)
    {
        if (!Allowed(c, c.Watch.Work.Take(), "too many requests for the sides")) return true;
        long? Asked(string key) => (values.FirstOrDefault() as LuaTable)?[key] as long?;
        switch (what)
        {
            case "RecommendedCamp":
                await OfferSides(c, stop);
                return true;
            case "GetCampMemberStatus" when Asked("nTargetCamp") is Sides.Red or Sides.Blue:
                if (await MayNotChoose(c, stop)) return true;
                long side = Asked("nTargetCamp")!.Value;
                var (red, blue) = OnSides();
                var (many, may) = side == Sides.Red ? Sides.Crowded(red, blue) : Sides.Crowded(blue, red);
                await c.Send(stop, World.InvokeClient, Sides.Window, "OnJoinCampCallback", side, new LText($"L(\"{many}\")"), new LText($"L(\"{may}\")"));
                return true;
            case "OnPlayerClickCamp" when Asked("nCamp") is Sides.Red or Sides.Blue:
                if (!await MayNotChoose(c, stop)) await ChooseSide(c, (int)Asked("nCamp")!.Value, stop);
                return true;
            case "QuitCampConfirm" or "QuitCamp":
                await LeaveSide(c, stop);
                return true;
        }
        return false;
    }

    /// <summary>How many of those who are here have chosen the red and the blue side.</summary>
    (int Red, int Blue) OnSides()
    {
        lock (_world)
        {
            var all = _online.Values.Where(o => o.Selected is not null).Select(SideOf).ToArray();
            return (all.Count(s => s == Sides.Red), all.Count(s => s == Sides.Blue));
        }
    }
    static int SideOf(Connection c) => Sides.Of(c.Selected?[IStorage.PreferenceKey] as LuaTable).Side;
    static long ThisWeek => Loot.Period(2, DateTime.Now);

    async Task OfferSides(Connection c, CancellationToken stop)
    {
        if (await MayNotChoose(c, stop)) return;
        var (red, blue) = OnSides();
        int own = _guilds.SideFor(Pid(c.Selected!)); // whoever is in a guild with a side can only choose that one
        await c.Send(stop, World.InvokeClient, Sides.Window, "OpenRecommendedCamp", (own != Sides.None ? own : Sides.Smaller(red, blue)) == Sides.Red);
    }

    /// <summary>Tells why somebody cannot choose a side now. False if he can.</summary>
    async Task<bool> MayNotChoose(Connection c, CancellationToken stop)
    {
        var (side, week) = Sides.Of(c.Selected![IStorage.PreferenceKey] as LuaTable);
        string? why = !Sides.Rules.Enabled ? "The host of this server has switched the two sides off."
            : c.Items!.Level < Sides.Rules.Level ? $"You can choose a side from level {Sides.Rules.Level} on."
            : side != Sides.None ? $"You belong to {Sides.Plain(side)} already. !side leave takes you out of it."
            : Sides.Rules.StayTheWeek && week == ThisWeek ? "You have left a side this week. You can choose again next week." : null;
        if (why is not null) await Tell(c, why, stop);
        return why is not null;
    }

    async Task ChooseSide(Connection c, int side, CancellationToken stop)
    {
        if (_guilds.SideFor(Pid(c.Selected!)) is var ours && Sides.Apart(ours, side)) { await Tell(c, $"Your guild fights for {Sides.Plain(ours)}. Choose that side too, or leave the guild first.", stop); return; }
        KeepSide(c, side);
        foreach (int button in Sides.Buttons) await c.Send(stop, CollectionNew, button, Owned(), 0);
        await Tell(c, $"You belong to {Sides.Plain(side)} now. Nobody can attack you until you switch faction mode on: skill window (K), page General.", stop);
        c.Log($"Chose side {side}");
    }

    async Task LeaveSide(Connection c, CancellationToken stop, bool atOnce = false)
    {
        var (side, week) = Sides.Of(c.Selected![IStorage.PreferenceKey] as LuaTable);
        if (side == Sides.None) { await Tell(c, "You do not belong to a side.", stop); return; }
        if (!atOnce && Sides.Rules.StayTheWeek && week == ThisWeek) { await Tell(c, "You have joined this week. You can leave from next week on.", stop); return; }
        KeepSide(c, Sides.None);
        await SendMounts(c, stop); // the buttons go
        await Tell(c, $"You have left {Sides.Plain(side)}.", stop);
        c.Log($"Left side {side}");
    }

    void KeepSide(Connection c, int side)
    {
        long pid = Pid(c.Selected!);
        var next = Sides.With(c.Selected![IStorage.PreferenceKey] as LuaTable, side, ThisWeek);
        c.Selected = PlayerPreferences.With(c.Selected!, IStorage.PreferenceKey, next);
        Store(c, IStorage.PreferenceKey, next);
        _fight.TakeSide(pid, side);
        var frame = World.TakesSide(pid, side);
        lock (_world) foreach (var o in Viewers(pid)) o.Post(World.SyncUpdate, frame);
        DropSideTitles(c);
        _guilds.SideOfMember(c);
    }

    /// <summary>The page for fights between players in the window of the character counts whom one has helped to defeat, see <see cref="Sides.Victories"/>.</summary>
    async Task SendVictories(Connection c, CancellationToken stop)
    {
        if (SideOf(c) is var side && side == Sides.None) return;
        var (daily, weekly) = Sides.Victories(c.Selected![IStorage.PreferenceKey] as LuaTable, Loot.Period(1, DateTime.Now), ThisWeek);
        var (week, day) = Sides.Counters(side);
        await c.Send(stop, CustomValues, Pid(c.Selected!), new LuaTable().Set(week, weekly).Set(day, daily), false, new LuaTable());
    }

    async Task CountVictories(Connection c, CancellationToken stop)
    {
        bool news = false;
        for (; c.Victories.TryDequeue(out int map); news = true)
        {
            if (SideOf(c) == Sides.None) continue;
            var next = Sides.WithVictory(c.Selected![IStorage.PreferenceKey] as LuaTable, Loot.Period(1, DateTime.Now), ThisWeek, Sides.IsEvent(DateTime.Now, map));
            c.Selected = PlayerPreferences.With(c.Selected!, IStorage.PreferenceKey, next);
            Store(c, IStorage.PreferenceKey, next);
            await Achieve(c, d => d.Count(Achievements.Victory), stop);
        }
        if (news) await SendVictories(c, stop);
    }

    /// <summary>An entry of the collections: the button for faction mode on the General page.</summary>
    static LuaTable Owned() => new LuaTable().Set("clv", 1).Set("exp", 0).Set("count", 1).Set("stamp", 0);
    static IEnumerable<object?> SideButtons(Connection c) => SideOf(c) == Sides.None ? [] : Sides.Buttons.Select(b => (object?)new LuaTable((long)b, Owned()));

    /// <summary>The button for faction mode. The program of the skill switches it, and afterwards the button rests until six in the morning.</summary>
    async Task PressSide(Connection c, int button, CancellationToken stop)
    {
        long pid = Pid(c.Selected!);
        if (SideOf(c) == Sides.None) { await Tell(c, "Choose a side first: !side opens the window.", stop); return; }
        if (_cooldowns.Rests(pid, button, new(0, []))) { await Tell(c, "Faction mode can be switched again at 6:00.", stop); return; }
        if (_fight.HasProgram(Sides.Switch)) await Use(c, World.Cast.Asked(Sides.Switch, 0, null, c.Place, null, (ushort)Random.Shared.Next(1, 10001)), null, true, stop);
        else await SwitchSide(c, !_fight.SideOf(pid).Fights, stop); // without the programs of the client
    }

    async Task SwitchSide(Connection c, bool on, CancellationToken stop)
    {
        if (!_fight.SetFights(Pid(c.Selected!), on)) { await Tell(c, "Choose a side first: !side opens the window.", stop); return; }
        await Hint(c, on ? "阵营模式已开启" : "阵营模式已关闭", stop);
    }

    /// <summary>The program lets a button rest.</summary>
    void RestButton(long pid, int button, int time)
    {
        Connection? c;
        lock (_world) c = _online.GetValueOrDefault(pid);
        if (c is not null) foreach (var m in _cooldowns.Used(pid, button, new(time, []))) c.Post(World.ScriptFrame, Pickle.Pack(m));
    }

    /// <summary>A program shows a line of the original in the middle of the screen, in the language of the client.</summary>
    void HintTo(long pid, string text)
    {
        Connection? c;
        lock (_world) c = _online.GetValueOrDefault(pid);
        c?.Post(World.ScriptFrame, Pickle.Pack(World.ChatMessage, 62, "", new LText($"L(\"{text}\")"), null));
    }

    bool AreMates(long a, long b)
    {
        lock (_world) return _online.GetValueOrDefault(a) is { Team: not 0 } x && _online.GetValueOrDefault(b) is { } y && x.Team == y.Team;
    }

    /// <summary>Somebody has fallen to a player of the other side. Both hear by whom.</summary>
    void TellBeaten(long who, long by, long[] helped)
    {
        Connection? loser, winner;
        lock (_world)
        {
            (loser, winner) = (_online.GetValueOrDefault(who), _online.GetValueOrDefault(by));
            if (loser is null || winner is null) return;
            if (loser.Place.Copy?.Match is { } match)
            {
                NoteDefeat(match, loser, winner);
                return;
            }
            if (loser.Place.Copy?.Contest is { } game) { if (game.Of(who) is { } fallen) fallen.BeatenBy = by; return; }
            foreach (long pid in helped) _online.GetValueOrDefault(pid)?.Victories.Enqueue(loser.Place.Map); // everybody who has hit him counts it
        }
        Say(loser, $"{NameOf(winner)} of {Sides.Plain(SideOf(winner))} has defeated you.");
        Say(winner, $"You have defeated {NameOf(loser)} of {Sides.Plain(SideOf(loser))}.");
        Program.Log($"Sides: {by} has defeated {who} on map {winner.Place.Map}");
        static void Say(Connection to, string text) => to.Post(World.ScriptFrame, Pickle.Pack(World.ChatMessage, 63, "", text, null));
    }

    /// <summary>!side opens the window or tells the own side, "leave" goes. An administrator may also switch at any time and choose without the window.</summary>
    async Task<bool> SideCommand(Connection c, string line, CancellationToken stop)
    {
        var w = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (!w[0].Equals("!side", StringComparison.OrdinalIgnoreCase)) return false;
        if (!c.InWorld || !Allowed(c, c.Watch.Lines.Take(), "too many chat lines")) return true;
        long pid = Pid(c.Selected!);
        string what = w.ElementAtOrDefault(1)?.ToLowerInvariant() ?? "";
        var (side, fights) = (SideOf(c), _fight.SideOf(pid).Fights);
        switch (what)
        {
            case "" when side == Sides.None: await OfferSides(c, stop); break;
            case "": await Tell(c, $"You belong to {Sides.Plain(side)}, faction mode is {(fights ? "on" : "off")}. !side leave takes you out of it.", stop); break;
            case "leave": await LeaveSide(c, stop, atOnce: c.Admin); break;
            case "on" or "off" when c.Admin: await SwitchSide(c, what == "on", stop); break;
            case "red" or "blue" when c.Admin && Sides.Rules.Enabled: await ChooseSide(c, what == "red" ? Sides.Red : Sides.Blue, stop); break;
            default: await Tell(c, c.Admin ? "!side, !side leave, !side red or blue, !side on or off" : "!side or !side leave", stop); break;
        }
        return true;
    }
}
