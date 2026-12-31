namespace CloudriseReborn;

/// <summary>Achievements: what counts for which, how parts add up, and what the client hears.</summary>
static partial class SelfTest
{
    static void DeedRules()
    {
        if (Achievements.All.Count == 0) { Program.Log("Achievements: this export has none"); return; }
        var all = Achievements.All;
        Expect(all.Count > 1500 && all.Values.Count(d => d is { Shown: true, Keys.Length: > 0 }) > 350 && all.Values.All(d => d.Total > 0), "Erfolge: die Liste des Spiels ist da");
        var gone = all.Values.SelectMany(d => d.Parts).Where(p => !all.ContainsKey(p)).ToArray();
        Expect(gone.Length < 30, $"Erfolge: Teile gibt es ({gone.Length} fehlen: {string.Join(", ", gone.Take(9))})");

        // 1 and 2 ask for the levels 10 and 20, both look at the same hidden counter
        var s = new Achievements.State(1);
        Expect(s.Reach(Achievements.Level, 9) is { Done: [1] } news && news.Moved.IsSupersetOf([1, 2, Achievements.LevelsGained]) && s.Has(1) && !s.Has(2) && s.NowOf(2) == 9 && s.Points == all[1].Points, "Erfolge: Stufe 10 ist einer, der nächste ist unterwegs");
        Expect(s.Reach(Achievements.Level, 9) is null && s.Reach(Achievements.Level, 4) is null, "Erfolge: nichts geht zurück");

        // A boss in a plain sentence: which one it is comes from the dungeons
        Expect(s.Reach(Achievements.Boss(1010, 1, 197), 1) is { Done: [862] } && s.Reach(Achievements.Boss(1010, 1, 197), 1) is null, "Erfolge: ein Boss in seinem Dungeon, einmal");
        var fights = all.Where(d => d.Value.Keys.Any(k => k.StartsWith("fight ", StringComparison.Ordinal))).Select(d => d.Key).ToHashSet();
        var found = (from d in Dungeons.All from mode in d.Value.Modes.Keys from stop in d.Value.Stops.Concat(d.Value.Finale(mode) is { } end ? [end] : []) from b in stop.Bosses from id in Achievements.For(Achievements.Boss(d.Key, mode, b.Tid)) select id).ToHashSet();
        Program.Log($"Achievements: {found.Count} of {fights.Count} bosses named in a sentence are known, not those of {string.Join(", ", fights.Except(found).Take(40))}");
        Expect(found.Count > 90, "Erfolge: die meisten Bosse, die ein Satz nennt, gibt es hier");

        // Ten times of something, and a whole that is done with its last part
        long gathered = Achievements.For(Achievements.Gathering).Min(id => all.Where(w => w.Value.Parts.Contains(id)).Min(w => w.Value.Total));
        for (int i = 1; i < gathered; i++) s.Count(Achievements.Gathering);
        Expect(s.Count(Achievements.Gathering) is { Done.Count: 1 }, $"Erfolge: beim {gathered}. Sammeln");
        var (whole, parts) = all.Where(d => d.Value is { Whole: true, Parts.Length: > 1 } && d.Value.IsFor(1) && d.Value.Total == d.Value.Parts.Length && d.Value.Parts.All(p => all.GetValueOrDefault(p) is { Keys.Length: > 0, Total: 1 } one && one.IsFor(1) && one.Keys[0].StartsWith("quest ", StringComparison.Ordinal)))
            .Select(d => (d.Key, d.Value.Parts)).First();
        foreach (int part in parts[..^1]) s.Reach(all[part].Keys[0], 1);
        Expect(!s.Has(whole) && s.NowOf(whole) == parts.Length - 1 && s.Reach(all[parts[^1]].Keys[0], 1)!.Done.Contains(whole), $"Erfolge: {whole} ist fertig, wenn alle seine Teile es sind");

        // What the server counts by itself: chapters of the story, spirits, reputation, collections and fine equipment
        Expect(Achievements.Counters.Keys.All(all.ContainsKey) && Achievements.Counters.All(n => all[n.Key].Keys is [var key] && key == n.Value), "Erfolge: alle versteckten Zähler stehen in der Liste");
        var story = all.First(d => d.Value is { Whole: true, Total: 4 } && d.Value.IsFor(1) && d.Value.Parts.Order().SequenceEqual([2054, 2055, 2056, 2057])).Key;
        for (int i = 1; i <= 3; i++) s.Reach(Achievements.Chapter(i), 1);
        Expect(!s.Has(story) && s.Reach(Achievements.Chapter(4), 1)?.Done.Contains(story) == true, "Erfolge: die ersten vier Kapitel der Geschichte");
        for (int i = 1; i < 5; i++) s.Count(Achievements.Spirit(1));
        Expect(!s.Has(451) && s.Count(Achievements.Spirit(1))?.Done.Contains(451) == true && !s.Has(461), "Erfolge: fünf Geister, egal wie schwer");
        Expect(s.Reach(Achievements.Renown(26, 11), 1) is null && s.Reach(Achievements.Renown(26, 12), 1)?.Done.Contains(10001) == true, "Erfolge: das höchste Ansehen bei einer Fraktion");
        int[] places = [1, 2, 3, 4, 5, 6, 7, 8, 9, 11, 17, 18, 19, 20, 21];
        foreach (int place in places[1..]) s.Reach(Achievements.Wears(3, place), 1);
        Expect(!s.Has(668) && s.Reach(Achievements.Wears(3, 1), 1)?.Done.Contains(668) == true && !s.Has(669), "Erfolge: an allen fünfzehn Stellen ein gutes Stück");
        Expect(s.Reach(Achievements.Collected(219), 1)?.Done.Contains(775) == true, "Erfolge: ein Schatz in der Sammlung");

        // Around a named part of a map, not anywhere on it
        var (corner, spot) = all.Where(d => d.Value is { Spot: not null, Keys.Length: 1 } && d.Value.IsFor(1)).Select(d => (d.Key, d.Value)).First();
        int map = int.Parse(spot.Keys[0].Split(' ')[1]);
        s.Walk(map, spot.Spot![0] + 90_000, spot.Spot[1]);
        Expect(!s.Has(corner) && s.Walk(map, spot.Spot[0] + 1000, spot.Spot[1])?.Done.Contains(corner) == true, "Erfolge: ein Ort zählt, wenn man dort ist");

        // Another class has others, and all of it is kept
        var strange = all.Where(d => d.Value.Keys.Length == 1 && !d.Value.IsFor(1)).Select(d => d.Value.Keys[0]).FirstOrDefault(k => Achievements.For(k).All(id => !all[id].IsFor(1)));
        Expect(strange is null || s.Reach(strange, 1) is null, "Erfolge: einer anderen Klasse zählen nicht");
        var kept = Achievements.State.From(new LuaTable().Set(Achievements.Key, s.Save()), 1);
        Expect(kept.Points == s.Points && kept.NowOf(2) == 9 && kept.Has(862) && kept.Table().Hash.Count == s.Table().Hash.Count && kept.Table([862])[862L] is LuaTable one && one["now"] is 1L && one["time"] is long, "Erfolge: gespeichert und für das Spiel");
    }

    static bool HasCounted(Connection? c, string key) => Achievements.For(key) is { Count: > 0 } ids && ids.Any(id => c?.Deeds?.NowOf(id) > 0);

    /// <summary>A treasure goes from the bag into the collections, once. The next list still has it, and a second one stays where it is.</summary>
    static async Task Collecting(Game game, Peer a, long pidA, Func<Peer, object?[], Task<(List<object?[]> Said, List<byte[]> Frames)>> send)
    {
        const int Earring = 16777813; // 宝藏·琉璃珰
        var c = game.PlayerForTest(pidA)!;
        if (Items.UseOf(Earring) is not { Collects: > 0 and var entry }) { Program.Log("Collections: no item of this export leads into them"); return; }
        LuaTable? Mine() => ((LuaTable)c.Items!.Save()["items"]!).Array.OfType<LuaTable>().FirstOrDefault(i => Equals(i.Array[3], (long)Earring));
        await send(a, [115, 0, $"!item {Earring} 2"]);
        async Task<List<object?[]>> Use() { var i = Mine()!.Array; return (await send(a, [502, i[2], i[0], i[1]])).Said; }
        var said = await Use();
        Expect(said.Any(m => m is [277L, long id, LuaTable one, 0L] && id == entry && one["stamp"] is > 1_700_000_000L) && c.Items!.HasCollected(entry) && c.Items.Count(Earring) == 1, "Sammlung: ein Schatz kommt aus der Tasche hinein (277)");
        Expect(Achievements.For(Achievements.Collected(entry)).Count == 0 || HasCounted(c, Achievements.Collected(entry)), "Sammlung: ein Erfolg wartet darauf");
        said = await Use();
        Expect(!said.Any(m => m is [277L, ..]) && c.Items!.Count(Earring) == 1, "Sammlung: den zweiten braucht sie nicht, er bleibt");
        var again = Bag.From(c.Items!.Save(), c.Items.Vocation);
        Expect(again.HasCollected(entry) && again.CollectedSince(entry) == c.Items.CollectedSince(entry), "Sammlung: gespeichert mit der Tasche");
        await send(a, [140, Mine()!.Array[2], Mine()!.Array[0], Mine()!.Array[1]]);
    }

    /// <summary>The first word on the world channel is one, which is easy to do over a connection.</summary>
    static async Task Achieved(Peer a, long pidA, Func<Peer, object?[], Task<(List<object?[]> Said, List<byte[]> Frames)>> send)
    {
        if (Achievements.For(Achievements.WorldChannel) is not [var first, ..]) return;
        a.WithDeeds = true;
        var (said, frames) = await send(a, [115, 5, "Hallo Welt"]);
        Expect(said.Where(m => Equals(m[0], (long)Achievements.Told)).ToArray() is [[_, LuaTable news, true]] && news[(long)first] is LuaTable done && done["now"] is 1L && done["time"] is long at && Math.Abs(at - DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()) < 60_000,
            "Erfolge: das Spiel hört davon (339)");
        Expect(frames.Any(f => f.AsSpan().StartsWith(World.Renown(pidA, 0).AsSpan(0, 8)) && f.Length == World.Renown(pidA, Achievements.All[first].Points).Length), "Erfolge: und von den Punkten");
        Expect((await send(a, [115, 5, "Noch einmal"])).Said.All(m => !Equals(m[0], (long)Achievements.Told)), "Erfolge: nur beim ersten Mal");
        a.WithDeeds = false;
    }
}
