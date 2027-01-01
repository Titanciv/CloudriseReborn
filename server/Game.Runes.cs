namespace CloudriseReborn;

/// <summary>Boxes that let the player choose what comes out, and a command to try runes. Runes themselves go in with the other gems, see Game.Forge.cs.</summary>
sealed partial class Game
{
    /// <summary>The client's window for talking to people also opens for other things, under any name but "npc" (addons/Dialog).</summary>
    const string FromBox = "item";

    /// <summary>The box stays as it is until the answer comes.</summary>
    static async Task AskForChoice(Connection c, long box, int[] inside, CancellationToken stop)
    {
        c.Box = box;
        await c.Send(stop, SharedBank.Choice, "What would you like to take out?", new LuaTable(), new LuaTable([.. inside.Select(i => (object?)new LuaTable().Set("text", Goods.NameOf(i)).Set("data", (long)i))]), FromBox, box);
    }

    async Task<bool> TakeChoice(Connection c, long? answer, CancellationToken stop)
    {
        if (!c.InWorld || c.Items is not { } bag || c.Box is not { } box) return true;
        c.Box = null;
        if (bag.Find(box) is not { } at || at.Place != Bag.Pack || Items.UseOf(at.Tid) is not { Choose: true, Any: { } inside } || answer is not { } item || !inside.Contains((int)item)) return true;
        if (bag.UseItem(at.Place, at.Slot, WayOf(c), (int)item) is null) c.Log($"Box {at.Tid} cannot be opened now");
        else c.Log($"{Goods.NameOf((int)item)} out of {Goods.NameOf(at.Tid)}");
        await ItemNews(c, stop);
        return true;
    }

    /// <summary>!runes: what is worn. !runes 5: all runes of this class at this level, and what it takes to put them in.</summary>
    async Task<string> RunesFor(Connection c, int level, CancellationToken stop)
    {
        if (c.Items is not { } bag || c.Collected is not { } own) return "This character is not in the game";
        if (level > 0)
        {
            int[] new_ = [.. Runes.All.Values.Where(r => own.Fits(r.Collection)).Select(r => r.Collection)];
            foreach (int id in new_)
            {
                bool first = own.Take(new(1, 0, 0, [], Collection: id, CollectionLevel: level, CollectionExperience: 1));
                if (first) await TellCollected(c, id, 0, stop); else await TellGrown(c, id, stop);
            }
            foreach (int material in Runes.All.Values.SelectMany(r => r.Prices).SelectMany(p => p.Items).Select(i => i[0]).Distinct()) bag.Give(material, 20);
            bag.Pay(20_000);
            int jewel = bag.GiveJewel();
            SaveCollections(c);
            await ItemNews(c, stop);
            return $"{new_.Length} runes at level {level} and the material for 20 sockets. {(jewel != 0 ? $"Put on {Goods.NameOf(jewel)} from your bag. " : "")}Hold shift and left click the piece with the large socket, then Advanced Socket";
        }
        var worn = bag.OfRunes();
        return worn.Count == 0 ? "No rune is at work. !runes 5 gives all of them at level 5" : "At work: " + string.Join(", ", worn.Select(w => Runes.All.Values.First(r => r.Property == w.Key) is var r ? $"{RuneName(r)} {w.Value:0}" : ""));
    }

    /// <summary>The English name is that of the item it comes from.</summary>
    internal static string RuneName(Runes.Rune rune) => Items.HoldsCollection(rune.Collection) is > 0 and var item ? Goods.NameOf(item) is var name && name.EndsWith(" I", StringComparison.Ordinal) ? name[..^2] : name : rune.Name;
}
