namespace CloudriseReborn;

/// <summary>The worth of the wardrobe: how it adds up, its sets, and its rewards over the connection.</summary>
static partial class SelfTest
{
    static async Task Charming(Game game, Peer a, long pidA, Func<Peer, object?[], Task<(List<object?[]> Said, List<byte[]> Frames)>> send)
    {
        var c = game.PlayerForTest(pidA)!;
        a.WithCharm = true;
        int[] mine = [.. c.Mall!.Wallet.Clothes, .. Mall.All.Keys.Except(c.Mall.Wallet.Clothes).Take(3)];
        int piece = mine[^3], second = mine[^2], third = mine[^1], prize = Shops.GoodsOf(3).First(t => Items.Of(t)!.Stack >= 20);
        try
        {
            Charm.ForTest = new(new() { [100] = prize, [500] = prize }, new() { [7] = [new(2, 30), new(3, 1000)] }, new() { [piece] = [40, 7], [second] = [35, 7], [third] = [0, 9] }, new() { [1] = [200, 0] });
            Expect(Charm.Of([piece], []) is (40, { Count: 1 } one) && one[7] == 1 && Charm.Of([piece, second, third], []) is (105, { Count: 1 } two) && two[7] == 2 && Charm.Of([piece], [1, 2]).Sum == 240 && Charm.Of([], []).Sum == 0, "Garderobe: Stücke und Sätze zählen zusammen");
            async Task<List<byte[]>> Buy(int id) { await game.UnlockForTest(c, id); return (await send(a, [115, 0, ""])).Frames; }
            var frames = await Buy(piece);
            Expect(frames.Any(f => f.AsSpan().SequenceEqual(World.Charmed(pidA, 40, [], new Dictionary<int, int> { [7] = 1 }))), "Garderobe: ein neues Stück, und das Spiel erfährt den Wert (14)");
            Expect(!(await send(a, [Charm.Take, 100])).Said.Any(m => m[0] is 12L) && !c.Items!.HasCharm(100), "Garderobe: zu früh gibt es nichts");
            await Buy(second);
            int had = c.Items!.Count(prize);
            (_, frames) = await send(a, [Charm.Take, 100]);
            Expect(c.Items.Count(prize) == had + 1 && frames.Any(f => f.AsSpan().SequenceEqual(World.Charmed(pidA, 105, [(100, prize)], new Dictionary<int, int> { [7] = 2 }))), "Garderobe: die Belohnung kommt in die Tasche");
            await send(a, [Charm.Take, 100]);
            await send(a, [Charm.Take, 500]);
            await send(a, [Charm.Take, 77]);
            Expect(c.Items.Count(prize) == had + 1 && Bag.From(c.Items.Save(), c.Items.Vocation).HasCharm(100), "Garderobe: nur einmal, und es bleibt gespeichert");
        }
        finally { Charm.ForTest = null; a.WithCharm = false; }
        if (Charm.Data.Clothes.Count > 0) Expect(Charm.Data.Awards.Count > 0 && Charm.Data.Sets.Count > 0, "Garderobe: die Tabellen des Spiels haben Belohnungen und Sätze");
    }
}
