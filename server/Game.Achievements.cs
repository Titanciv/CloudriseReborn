namespace CloudriseReborn;

/// <summary>Achievements, see <see cref="Achievements"/>.</summary>
sealed partial class Game
{
    /// <summary>All the client has to know after a login. What somebody has done before there were achievements counts as well, but without a word for each.</summary>
    async Task ShowDeeds(Connection c, CancellationToken stop)
    {
        if (c.Items is not { } bag || c.Selected is not { } actor || Achievements.All.Count == 0) return;
        c.Deeds ??= Achievements.State.From(actor[IStorage.PreferenceKey] as LuaTable, bag.Vocation);
        var done = new List<int>();
        foreach (var news in Known(c, c.Deeds, bag)) done.AddRange(news.Done);
        if (done.Count > 0) await Reward(c, done, false, stop);
        KeepDeeds(c);
        await c.Send(stop, Achievements.Told, c.Deeds.Table(), false);
    }

    /// <summary>What can be found out again at any time.</summary>
    IEnumerable<Achievements.News> Known(Connection c, Achievements.State deeds, Bag bag)
    {
        var all = new List<Achievements.News?> { deeds.Reach(Achievements.Level, bag.Level - Levels.First), deeds.Reach(Achievements.Mounts, c.Mounts?.Ids.Count() ?? 0), deeds.Walk(c.Place.Map, c.Place.X, c.Place.Y) };
        var craft = Craft(c);
        all.Add(deeds.Reach(Achievements.Recipes, craft.Learned.Keys.Count(id => Crafting.Of(id) is { Cooking: false })));
        all.Add(deeds.Reach(Achievements.Dishes, craft.Learned.Keys.Count(id => Crafting.Of(id) is { Cooking: true })));
        for (int level = _homes.Of(c.Account)?.Level ?? 0; level > 0; level--) all.Add(deeds.Reach(Achievements.Home(level), 1));
        if (_homes.Of(c.Account) is { } home) all.Add(deeds.Reach(Achievements.HomeRecipes, home.Recipes.Count));
        if (c.Quests is { } quests)
        {
            all.AddRange(quests.Done.Select(id => deeds.Reach(Achievements.Quest(id), 1)));
            all.AddRange(ChaptersOver(c).Select(n => deeds.Reach(Achievements.Chapter(n), 1)));
            foreach (int faction in Reputations.Factions.Keys) all.AddRange(Renowned(quests, faction).Select(key => deeds.Reach(key, 1)));
        }
        all.AddRange(Finery(bag).Select(key => deeds.Reach(key, 1)));
        all.AddRange((c.Mounts?.Ids ?? []).Concat(c.Collected?.Ids ?? []).Select(id => deeds.Reach(Achievements.Collected(id), 1)));
        return all.OfType<Achievements.News>();
    }

    /// <summary>The chapters whose quests somebody has done.</summary>
    static IEnumerable<int> ChaptersOver(Connection c) => c.Quests is not { } s ? [] : (Chapters.All.GetValueOrDefault(s.Vocation) ?? [])
        .Where(n => Achievements.For(Achievements.Chapter(n.Key)).Count > 0 && Chapters.QuestsDone(n.Value, s, DateTimeOffset.UtcNow, SideOf(c))).Select(n => n.Key);

    /// <summary>Every level of reputation somebody has reached with a faction.</summary>
    static IEnumerable<string> Renowned(Quests.State s, int faction) => Enumerable.Range(1, Math.Max(0, s.Standing.LevelOf(faction) - Reputations.Hidden)).Select(level => Achievements.Renown(faction, level));

    /// <summary>A dungeon that is no raid counts once for every run, however it tells that it is over.</summary>
    async Task CountRun(Connection c, Instance copy, CancellationToken stop)
    {
        GuildRun(copy);
        RankRun(copy);
        await PayRun(c, copy, stop);
        if (!Dungeons.IsRaid(copy.Book) && copy.See($"counted/{Pid(c.Selected!)}")) await Achieve(c, d => d.Count(Achievements.SmallDungeon), stop);
    }

    /// <summary>A boss of a raid counts once until its rewards reset: "without having beaten it before" says the client.</summary>
    async Task CountRaidBoss(Connection c, Instance copy, int tid, CancellationToken stop)
    {
        GuildBoss(copy, tid);
        const int Remembered = 2000; // added to the difficulty, beside what gave reputation
        if (!Dungeons.IsRaid(copy.Book) || c.Items is not { } bag || !Dungeons.All[copy.Book].Stops.Any(s => s.Bosses.Any(b => b.Tid == tid))) return;
        long period = Loot.Period(Dungeons.All[copy.Book].Modes[copy.Difficulty].Refresh, DateTime.Now);
        if (bag.Claimed(copy.Book, copy.Difficulty + Remembered, tid, period)) return;
        bag.Claim(copy.Book, copy.Difficulty + Remembered, tid, period);
        Store(c, ItemKey, bag.Save());
        await Achieve(c, d => d.Count(Achievements.RaidBoss), stop);
    }

    /// <summary>What is worn now, by quality and place.</summary>
    static IEnumerable<string> Finery(Bag bag) =>
        from place in Enumerable.Range(1, 21)
        where bag.At(bag.Worn, place) is { } piece && Equips.Of(piece.Tid) is { } kind && kind.Quality > 0
        from quality in Enumerable.Range(1, Equips.Of(bag.At(bag.Worn, place)!.Value.Tid)!.Quality)
        select Achievements.Wears(quality, place);

    /// <summary>Several things of which each counts once.</summary>
    async Task Achieve(Connection c, IEnumerable<string> keys, CancellationToken stop)
    {
        foreach (string key in keys.Where(key => Achievements.For(key).Count > 0)) await Achieve(c, d => d.Reach(key, 1), stop);
    }

    /// <summary>Something has happened that achievements may wait for.</summary>
    async Task Achieve(Connection c, Func<Achievements.State, Achievements.News?> what, CancellationToken stop)
    {
        if (c.Deeds is not { } deeds || what(deeds) is not { } news) return;
        if (news.Done.Count > 0) await Reward(c, news.Done, true, stop);
        KeepDeeds(c);
        await c.Send(stop, Achievements.Told, deeds.Table(news.Moved), true);
        if (news.Done.Count == 0) return;
        await ItemNews(c, stop);
        if (c.Quests is { } s) await Biographies.Refresh(c, s, stop); // one of them can open a biography
    }

    /// <summary>A home is new or has a higher level: everybody of its account who is there hears of it in his own turn.</summary>
    void HomeGrown(Home home)
    {
        foreach (var o in SignedIn().Where(o => Owns(o, home)))
            for (int level = 1; level <= home.Level; level++) o.Happened.Enqueue(Achievements.Home(level));
    }

    /// <summary>Points, things and titles. What does not fit into the bag waits for room.</summary>
    async Task Reward(Connection c, List<int> done, bool heard, CancellationToken stop)
    {
        foreach (int id in done)
        {
            var deed = Achievements.All[id];
            foreach (var gift in deed.Gifts) if (gift is [var item, var count] && Items.Of(item) is not null) c.Items!.Await(item, count, true);
            if (deed.Title != 0) await GiveTitle(c, deed.Title, stop);
        }
        if (heard) await c.SendFrame(World.SyncUpdate, World.Renown(Pid(c.Selected!), c.Deeds!.Points), stop);
        c.Log($"Achievements: {string.Join(", ", done.Take(30))}, {c.Deeds!.Points} points");
    }

    void KeepDeeds(Connection c)
    {
        var next = PlayerPreferences.With(c.Selected![IStorage.PreferenceKey] as LuaTable, Achievements.Key, c.Deeds!.Save());
        c.Selected = PlayerPreferences.With(c.Selected!, IStorage.PreferenceKey, next);
        Store(c, IStorage.PreferenceKey, next);
    }
}
