namespace CloudriseReborn;

/// <summary>The rewards of the wardrobe for what somebody has collected, see <see cref="Charm"/>.</summary>
sealed partial class Game
{
    static long CharmOf(Connection c, out SortedDictionary<int, int> pieces)
    {
        var (sum, all) = c.Mall is { Wallet: var wallet } ? Charm.Of(wallet.Clothes, wallet.MountIds) : (0, []);
        pieces = all;
        return sum;
    }

    /// <summary>On arrival, and whenever the account has something new.</summary>
    static void TellCharm(Connection c)
    {
        if (c.Items is not { } bag || c.Selected is not { } actor || Charm.Data is { Clothes.Count: 0, Mounts.Count: 0 }) return;
        long sum = CharmOf(c, out var pieces);
        c.Post(World.SyncUpdate, World.Charmed(Pid(actor), sum, bag.CharmTaken, pieces));
    }

    /// <summary>For the self-test: clothes from an item.</summary>
    internal Task UnlockForTest(Connection c, int clothes) => UnlockClothes(c, clothes, CancellationToken.None);

    async Task<bool> CharmMessage(Connection c, int msg, object?[] a, CancellationToken stop)
    {
        if (msg != Charm.Take) return false;
        if (!c.InWorld || c.Items is not { } bag || !Holds(c) || At(a, 0) is not (> 0 and <= int.MaxValue and var at) || !Charm.Data.Awards.TryGetValue((int)at, out int thing)) return true;
        if (bag.HasCharm((int)at) || CharmOf(c, out _) < at) { c.Log($"Reward of the wardrobe for {at}: not now"); return true; }
        bag.TakeCharm((int)at, thing);
        bag.Await(thing, 1, true); // what does not fit into the bag waits for room
        Store(c, ItemKey, bag.Save());
        TellCharm(c);
        await ItemNews(c, stop);
        c.Log($"Reward of the wardrobe for {at}: {thing}");
        return true;
    }
}
