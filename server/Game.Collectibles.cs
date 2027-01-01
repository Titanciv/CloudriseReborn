using System.Globalization;

namespace CloudriseReborn;

/// <summary>Collections in the game: from items, quests and hidden places. Read from modules/item/collection and addons/Collection/Treasure.</summary>
sealed partial class Game
{
    const int CollectionExperience = 261, RaiseCollection = 53;
    const int OpensBook = 7; // the reason in 277 with which the client opens a new book right away

    /// <summary>Whether a character has a collection, also one of those with a file of their own.</summary>
    internal static bool HasCollection(Connection c, int id) => id is Treasures.Compass or WorldBosses.Seal || (id == Spirits.Lantern ? HasLantern(c) : c.Collected?.Has(id) == true);

    static Collectibles.State CollectionsOf(Wallet wallet, LuaTable actor) => Collectibles.State.From(wallet, actor[IStorage.CollectionKey] as LuaTable, actor["prop_base_vocation"] is long v and >= 0 and < 31 ? (int)v : 0,
        (actor[IStorage.PreferenceKey] as LuaTable)?[Collectibles.FoundKey] as LuaTable);

    /// <summary>In one go with the item that is gone, so neither is there twice after a crash.</summary>
    void SaveCollections(Connection c)
    {
        using (_store.Together())
        {
            Store(c, IStorage.CollectionKey, c.Collected!.Save());
            SaveWallet(c);
            if (c.Items is { } bag) Store(c, ItemKey, bag.Save());
        }
    }

    async Task<bool> CollectionMessage(Connection c, int msg, object?[] a, CancellationToken stop)
    {
        if (msg != RaiseCollection) return false;
        if (!c.InWorld || c.Collected is not { } own || At(a, 0) is not (> 0 and <= int.MaxValue and var id)) return true;
        if (!own.Raise((int)id)) { c.Log($"Collection {id} cannot be raised"); return true; }
        SaveCollections(c);
        await TellGrown(c, (int)id, stop);
        return true;
    }

    /// <summary>What the character should have by now. Listed: the client gets the whole list later. Back: also what earlier quests would have given.</summary>
    async Task GrantCollections(Connection c, CancellationToken stop, bool listed = false, bool back = false)
    {
        if (c.Collected is not { } own || c.Items is not { } bag || c.Quests is not { } s) return;
        int[] news = [.. Collectibles.Earned(s, bag, back).Distinct().Where(own.Add)];
        if (news.Length == 0) return;
        SaveCollections(c);
        c.Log($"Collections by quests and level: {string.Join(", ", news)}");
        foreach (int id in news) await TellCollected(c, id, 0, stop, listed);
        if (!back) await Biographies.Refresh(c, s, stop);
    }

    /// <summary>Listed: the whole list follows, so only the others of the account hear of it.</summary>
    async Task TellCollected(Connection c, int id, int reason, CancellationToken stop, bool listed = false)
    {
        if (!listed)
        {
            await c.Send(stop, CollectionNew, id, c.Collected!.Record(id), reason);
            HideThings(c, id);
        }
        await Achieve(c, d => d.Reach(Achievements.Collected(id), 1), stop);
        if (id == Collectibles.Pearl && !listed) await Relearn(c, stop); // on arrival that comes later
        foreach (var o in Sharing(c, id))
        {
            o.Post(World.ScriptFrame, Pickle.Pack(CollectionNew, id, o.Collected!.Record(id), 0));
            HideThings(o, id);
        }
    }

    async Task TellGrown(Connection c, int id, CancellationToken stop)
    {
        var now = c.Collected!.Get(id)!.Value;
        await c.Send(stop, CollectionGrown, id, now.Level, now.Experience);
        // This one also tells the player that the next level can be taken
        if (!Collectibles.All[id].Grows) await c.Send(stop, CollectionExperience, id, now.Experience);
        foreach (var o in Sharing(c, id)) o.Post(World.ScriptFrame, Pickle.Pack(CollectionGrown, id, now.Level, now.Experience));
    }

    /// <summary>Other characters of the account in the game, if it is one they share.</summary>
    IEnumerable<Connection> Sharing(Connection c, int id) => !Collectibles.All[id].Shared || c.Mall is not { Wallet: var wallet } ? []
        : SignedIn().Where(o => o != c && o.InWorld && o.Mall?.Wallet == wallet && o.Collected?.Fits(id) == true);

    /// <summary>An item that holds a collection. False if it is none.</summary>
    async Task<bool> UseCollectionItem(Connection c, int place, int slot, CancellationToken stop)
    {
        var bag = c.Items!;
        if (bag.At(place, slot) is not { } item || Items.UseOf(item.Tid) is not { Collection: > 0 } use) return false;
        if (c.Collected is not { } own || !own.Takes(use)) // nothing is used up
        {
            bag.Refuse(place, slot);
            await Tell(c, c.Collected?.Has(use.Collection) == true || HasCollection(c, use.Collection) ? "You already have this collection." : "Your character cannot use this for a collection yet.", stop);
        }
        else if (bag.UseItem(place, slot) is not null)
        {
            bool isNew = own.Take(use);
            SaveCollections(c);
            c.Log($"Collection {use.Collection} {(isNew ? "is new" : "has grown")}");
            if (isNew) await TellCollected(c, use.Collection, Collectibles.All[use.Collection].Kind == Collectibles.Book ? OpensBook : 0, stop);
            else await TellGrown(c, use.Collection, stop);
            if (isNew && Find(item.Tid) is { } kind) await Achieve(c, d => d.Count(kind == Achievements.Treasure ? Achievements.NewTreasure : Achievements.NewPicture), stop);
            if (isNew && c.Quests is { } s) await Biographies.Refresh(c, s, stop);
        }
        await ItemNews(c, stop);
        return true;
    }

    /// <summary>What a find of a treasure map is, by the name of the client: a treasure, a picture, or nothing that counts.</summary>
    static string? Find(int item) => Goods.NamesOf(item) is [var name, ..] ? name.StartsWith("宝藏·", StringComparison.Ordinal) ? Achievements.Treasure : name.StartsWith("图鉴·", StringComparison.Ordinal) ? Achievements.Picture : null : null;

    // ---- hidden in the world ----

    /// <summary>
    /// On arrival: what the player has found of this map, and what lies close by. The compass points at it, and sounds when it is near, unless the player switched it off. The same goes for the
    /// chests of treasure maps.
    /// </summary>
    void PresentThings(Connection c)
    {
        if (c.Collected is not { } own) return;
        TellFound(c);
        WatchThings(c);
        if (c.Place.Copy is null && !c.CompassOff && Collectibles.HiddenOn(c.Place.Map).Any(own.Seeks)) _fight.Sense(Pid(c.Selected!), true);
    }

    /// <summary>
    /// Every half second while the player walks. Only who lacks a hidden thing sees it, and only from nearby: the compass of the client points at everything it knows of, however far away.
    /// </summary>
    void WatchThings(Connection c)
    {
        if (c.Place.Copy is not null || c.Collected is not { } own) return;
        foreach (int id in Collectibles.HiddenOn(c.Place.Map))
        {
            var (at, uid) = (Collectibles.Hidden[id].Place, Collectibles.UidOf(id));
            double far = Math.Sqrt(Math.Pow(at[0] - c.Place.X, 2) + Math.Pow(at[1] - c.Place.Y, 2));
            if (c.Sees(uid)) { if (far > HideBeyond) PutAway(c, uid); }
            else if (far < ShowAt && own.Seeks(id)) Present(c, Collectibles.ThingOf(id));
        }
    }

    internal void WatchThingsForTest(Connection c) => WatchThings(c);
    internal bool WearsForTest(long pid, int buff) => _fight.Wears(pid).Any(b => b.Tid == buff);

    static void PutAway(Connection c, long uid) { if (c.Hide(uid)) c.Post(World.SyncLeave, World.Leave([uid])); }

    /// <summary>The client asks for its map (OnTreasureInit).</summary>
    Task<bool> ThingsButton(Connection c, object?[] values, CancellationToken stop)
    {
        if (c.InWorld && values is [long map, ..] && map == c.Place.Map && c.Watch.Treasure.Take()) TellThings(c);
        return Task.FromResult(true);
    }

    /// <summary>What the player has found, first as a property: the client looks there before it shows something hidden.</summary>
    void TellFound(Connection c)
    {
        if (c.Collected is not { } own) return;
        c.Post(World.SyncUpdate, World.Found(Pid(c.Selected!), Collectibles.Hidden.Keys.Where(own.HasFound)));
        TellThings(c);
    }

    /// <summary>
    /// How many things lie hidden on this map, how many of them are found, and where those lie: the client marks them on the map and counts above it. What is not found stays off the map, except for
    /// the few the client always shows, with "onMap" in server.json, and after !collection map.
    /// </summary>
    static void TellThings(Connection c)
    {
        if (c.Place.Copy is not null || c.Collected is not { } own) return;
        int[] here = [.. Collectibles.HiddenOn(c.Place.Map).Where(own.CanFind)];
        if (here.Length == 0) return;
        bool all = Config.Now.Collections.OnMap || c.AllThings;
        var places = new LuaTable();
        foreach (int id in here)
            if (Collectibles.Hidden[id] is var h && (all || h.Shown || own.HasFound(id))) places.Set((long)id, string.Create(CultureInfo.InvariantCulture, $"{h.Place[0]:0}#{h.Place[1]:0}"));
        c.Post(World.ScriptFrame, Pickle.Pack(World.InvokeClient, "TREASURE", "InitPosEnd", here.Count(own.HasFound), here.Length, c.Place.Map, places, here.Count(id => Collectibles.Hidden[id].Shown)));
    }

    /// <summary>A collection has come from somewhere: what lies hidden with it is not there for this player any more.</summary>
    void HideThings(Connection c, int collection)
    {
        if (c.Collected is not { } own || Collectibles.HiddenWith(collection).ToArray() is not { Length: > 0 } things) return;
        foreach (int id in things) if (!own.Seeks(id)) PutAway(c, Collectibles.UidOf(id));
        TellFound(c);
    }

    /// <summary>The player clicks something hidden. False if it is nothing of that kind.</summary>
    async Task<bool> HiddenTalk(Connection c, long uid, CancellationToken stop)
    {
        if (Collectibles.HiddenOf(uid) is not (> 0 and var id)) return false;
        var at = Collectibles.Hidden[id];
        bool Open() => Holds(c) && c.Place.Copy is null && c.Place.Map == at.Map && c.Collected?.Seeks(id) == true;
        bool Close() => Math.Pow(at.Place[0] - c.Place.X, 2) + Math.Pow(at.Place[1] - c.Place.Y, 2) < DigReach * DigReach && Math.Abs(at.Place[2] - c.Place.Z) < 300;
        if (!Open() || !Allowed(c, Close(), "hidden thing too far away")) return true;
        await Cast(c, at.Time, "Searching", async () =>
        {
            if (!Open() || c.Items is not { } bag || !Allowed(c, Close(), "hidden thing too far away")) return false;
            var own = c.Collected!;
            bool had = at.Collection > 0 && own.Has(at.Collection);
            using (_store.Together())
            {
                own.Found.Add(id);
                Keep(c, Collectibles.FoundKey, own.SaveFound());
                if (at.Collection > 0) own.Take(new(1, 0, 0, [], Collection: at.Collection, CollectionExperience: at.Feeds)); // the second and later ones of a kind feed it
                if (at.Money > 0) bag.Pay(Config.Now.Money(at.Money));
                foreach (var gift in at.Items ?? []) if (Items.Of(gift[0]) is not null && Fitting(bag, gift[0], gift[1]) is > 0 and var fits) bag.Give(gift[0], fits);
                SaveCollections(c);
            }
            if (at.Collection > 0 && !had) await TellCollected(c, at.Collection, Collectibles.All[at.Collection].Kind == Collectibles.Book ? OpensBook : 0, CancellationToken.None);
            else
            {
                if (at.Collection > 0) await TellGrown(c, at.Collection, CancellationToken.None);
                TellFound(c);
            }
            PutAway(c, uid);
            await ItemNews(c, CancellationToken.None);
            int[] here = [.. Collectibles.HiddenOn(at.Map).Where(own.CanFind)];
            await Tell(c, $"Hidden things on this map: {here.Count(own.HasFound)} of {here.Length} found.", CancellationToken.None);
            if (at.Collection > 0) await Tell(c, $"{World.CollectionLink(at.Collection)} is in your collection now, not in your bag.{(Collectibles.All[at.Collection].Kind == Collectibles.Book ? " Click its name here to read it" : "")}", CancellationToken.None);
            c.Log($"Found hidden thing {id} ({at.Name}) on map {at.Map}{(at.Collection > 0 ? $", collection {at.Collection}" : "")}");
            if (c.Quests is { } s) await Biographies.Refresh(c, s, CancellationToken.None);
            return true;
        }, stop);
        return true;
    }

    /// <summary>!collection find and !collection map, for whoever tests.</summary>
    async Task FindCommand(Connection c, int? collection, Func<string, Task> say, CancellationToken stop)
    {
        if (c.Collected is not { } own) return;
        var left = collection is { } id ? Collectibles.HiddenWith(id).ToArray() : [.. Collectibles.Hidden.Keys.Where(own.Seeks)];
        double Way(int thing) => Collectibles.Hidden[thing] is var h && h.Map != c.Place.Map ? 1e9 + h.Map : Math.Pow(h.Place[0] - c.Place.X, 2) + Math.Pow(h.Place[1] - c.Place.Y, 2);
        if (left.Length == 0) { await say(collection is null ? "You have found everything that is hidden." : "This collection does not lie hidden anywhere."); return; }
        int next = left.OrderBy(t => own.Seeks(t) ? 0 : 1).ThenBy(Way).First();
        var at = Collectibles.Hidden[next];
        await say($"Hidden thing {next}, {at.Name}, on map {at.Map}{(own.Seeks(next) ? "" : ". You have it already, so it is not there for you")}");
        await GoTo(c, new(at.Map, at.Place[0], at.Place[1], at.Place[2], 0), stop);
    }
}
