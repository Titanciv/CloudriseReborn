namespace CloudriseReborn;

/// <summary>
/// Things one collects by using an item: treasures and pictures from treasure maps, books, letters. The client shows them in its window of collections, has all their texts and works out how
/// many there are. The server only keeps which ones a character has, with the claims of the bag. Mounts, gestures and what everybody has come from other places into the same list.
/// </summary>
sealed partial class Game
{
    /// <summary>Whether the item of an entry would add anything. What belongs to other parts of this server is there already.</summary>
    static bool MayCollect(Connection c, int id) => c.Items is { } bag && !bag.HasCollected(id) && !Mounts.All.ContainsKey(id) && id is not (Treasures.Compass or Spirits.Lantern or WorldBosses.Seal)
        && !Sides.Buttons.Contains(id) && !Gestures.Own.ContainsKey(id);

    static LuaTable Collected(long since) => new LuaTable().Set("clv", 1).Set("exp", 0).Set("count", 1).Set("stamp", since);
    static IEnumerable<object?> CollectedBy(Connection c) => c.Items?.Collected.Select(id => (object?)new LuaTable((long)id, Collected(c.Items.CollectedSince(id)))) ?? [];

    /// <summary>A new entry from an item that is used up. The caller saves the bag with it.</summary>
    async Task Collect(Connection c, int id, int item, CancellationToken stop)
    {
        long since = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        c.Items!.Collect(id, since);
        Store(c, ItemKey, c.Items.Save());
        await c.Send(stop, CollectionNew, id, Collected(since), 0);
        await Achieve(c, d => d.Reach(Achievements.Collected(id), 1), stop);
        if (Find(item) is { } kind) await Achieve(c, d => d.Count(kind == Achievements.Treasure ? Achievements.NewTreasure : Achievements.NewPicture), stop);
        c.Log($"Collected {id}");
    }

    /// <summary>What a find of a treasure map is, by the name of the client: a treasure, a picture, or nothing that counts.</summary>
    static string? Find(int item) => Goods.NamesOf(item) is [var name, ..] ? name.StartsWith("宝藏·", StringComparison.Ordinal) ? Achievements.Treasure : name.StartsWith("图鉴·", StringComparison.Ordinal) ? Achievements.Picture : null : null;
}
