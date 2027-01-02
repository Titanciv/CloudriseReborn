namespace CloudriseReborn;

/// <summary>What a quest gives. Which things, the client says in its list of item sources. Money, reputation, numbers and a choice between things only the tables of the original know, see <see cref="Origin.Pay"/>.</summary>
static partial class Quests
{
    const int MostThings = 6; // the client has places for so many

    public sealed record Gift(long Money, Origin.Good[] Goods, Origin.Good[] Choice, Reputations.Gain[] Renown);

    public static Gift GiftOf(int id, int vocation)
    {
        var listed = Items.RewardsOf(id, vocation);
        if (Origin.PayOf(id) is not { } pay) return new(Items.QuestMoney, [.. listed.Select(t => new Origin.Good(t, 1))], [], []);
        Origin.Good[] known = [.. pay.Goods.Where(g => g.IsFor(vocation))], choice = [.. pay.Choice.Where(g => g.IsFor(vocation))];
        return new(Config.Now.Money(pay.Money),
            [.. listed.Where(t => !known.Concat(choice).Any(g => g.Tid == t)).Select(t => new Origin.Good(t, 1)).Concat(known).Take(MostThings)], choice,
            [.. pay.Renown.Select(r => r with { Faction = r.Faction < 0 ? Reputations.OwnOf(vocation) : r.Faction }).Where(r => r.Faction > 0 && (r.Vocation < 0 || r.Vocation == vocation))]);
    }

    static LuaTable Reward(int id, State s)
    {
        var gift = GiftOf(id, s.Vocation);
        var t = new LuaTable().Set("RewardMoney", gift.Money).Set("RewardCoin", 0).Set("RewardEnergy", 0)
            .Set("RewardExp", Levels.OfQuest(All[id].Level, s.Level)).Set("RewardExpPVP", 0).Set("RewardGalaxy", 0).Set("RewardCoefficientID", 0);
        foreach (var (kind, goods) in new[] { ("RewardFixedItem", gift.Goods), ("RewardSelectItem", gift.Choice) })
            foreach (var (i, g) in goods.Index()) t.Set($"{kind}IDs{i + 1}", g.Tid).Set($"{kind}Num{i + 1}", g.Count).Set($"{kind}Bind{i + 1}", 1);
        foreach (var (i, r) in gift.Renown.Index()) t.Set($"RewardRepuID{i + 1}", r.Faction).Set($"RewardRepuXP{i + 1}", r.Points);
        return t;
    }

    /// <summary>Chosen: which one of those to choose from, beginning with 1, as the client sends it. It does not let anybody go without having chosen.</summary>
    static void Give(int id, State s, Bag bag, int chosen)
    {
        var gift = GiftOf(id, s.Vocation);
        bag.Pay(gift.Money);
        foreach (var g in gift.Goods) bag.Give(g.Tid, g.Count);
        if ((gift.Choice.ElementAtOrDefault(chosen - 1) ?? gift.Choice.FirstOrDefault()) is { } one) bag.Give(one.Tid, one.Count);
    }
}
