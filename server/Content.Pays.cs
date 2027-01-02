namespace CloudriseReborn;

/// <summary>What the original gives for a quest and for a dungeon that is done, see <see cref="Origin.Pay"/>.</summary>
static partial class Content
{
    /// <summary>Only things the installed client knows. Some cells name a list of equipment that only the original could open ("name#1#1"): for those the client has lists of its own.</summary>
    /// <param name="quest">Whether the installed client knows a quest. One of those that gives nothing is in the list as well.</param>
    internal static SortedDictionary<int, Origin.Pay> PayContent(Original tables, Func<int, bool> quest, Func<int, bool> item)
    {
        var all = new SortedDictionary<int, Origin.Pay>();
        foreach (var r in tables.Rows("quest/quest_reward.tab"))
        {
            if (r.Int("ID") <= 0 || !quest(r.Int("ID"))) continue;
            Origin.Good[] Goods(string kind) => [.. from n in Enumerable.Range(1, 6) let count = r.Int($"{kind}Num{n}") where count > 0
                from one in ForClasses(r.Own($"{kind}IDs{n}"), ThingOf) where item(one.Value) select new Origin.Good(one.Value, count, one.Vocation)];
            all[r.Int("ID")] = new(Math.Max(0, r.Int("RewardGold")))
            {
                Goods = Goods("RewardFixedItem"), Choice = Goods("RewardSelectItem"),
                Renown = [.. Enumerable.Range(1, 2).SelectMany(n => Renown(r.Own($"RewardRepuID{n}"), r.Int($"RewardRepuXP{n}")))],
            };
        }
        return all;
    }

    /// <summary>The window of a dungeon is a task for everybody in it, and this is what it gives once it is done.</summary>
    internal static SortedDictionary<int, Origin.Pay> RunContent(Original tables)
    {
        var all = new SortedDictionary<int, Origin.Pay>();
        foreach (var r in tables.Rows("quest/pubquest_reward.tab"))
            if (r.Int("ID") > 10_000 && new Origin.Pay(Math.Max(0, r.Int("RewardMoney"))) { Renown = Renown(r.Own("RewardRepuID"), r.Int("RewardRepuXP")) } is var pay && (pay.Money > 0 || pay.Renown.Length > 0)) all[r.Int("ID")] = pay;
        return all;
    }

    static Reputations.Gain[] Renown(string cell, int points) => points <= 0 ? [] : [.. ForClasses(cell, x => int.TryParse(x, out int n) ? n : 0).Select(x => new Reputations.Gain(x.Value, points, x.Vocation))];

    /// <summary>"40" is for everybody, "31#0#0" has a place for every class.</summary>
    static IEnumerable<(int Value, int Vocation)> ForClasses(string cell, Func<string, int> read)
    {
        var parts = cell.Split('#');
        for (int i = 0; i < parts.Length; i++) if (read(parts[i].Trim()) is not 0 and var value) yield return (value, parts.Length == 1 ? -1 : i);
    }

    static int ThingOf(string cell) => cell.Split('_') is [var kind, var number] && int.TryParse(kind, out int k) && int.TryParse(number, out int n) && k is > 0 and < 128 && n > 0 ? k << 24 | n : 0;
}
