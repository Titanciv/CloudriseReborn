namespace CloudriseReborn;

/// <summary>
/// Runes (蕴灵, "Soulforce" in the English client). A rune is a curio of the collection with a level of its own. It goes into the large socket of jewellery as often as somebody likes, for money and a
/// material, and stays in the collection. What it does is a program of the client that looks at one property, and the property says the level (share/item_logic/equip_common, dealwith_senior).
/// </summary>
static class Runes
{
    public const int Insert = 547; // from the client: place, slot, socket, rune

    /// <summary>What putting it in costs. Items: number and count.</summary>
    public sealed record Price(int Money, int[][] Items);
    /// <summary>Type is the bit in the mask of a socket. AtOnce: of more pieces with the same rune only so many count, those of the highest level. Amounts: what the property is at each level.</summary>
    public sealed record Rune(string Name, int Type, int Collection, Gems.Rule[] Levels, Price[] Prices, int Property, double[] Amounts, int Slots, int Vocations, int AtOnce, int Passive);

    /// <summary>The first kind of gem that does not come from an item but from the collection.</summary>
    public const int FirstType = 32;
    /// <summary>The number of the property with this name, 0 if it is none of a rune.</summary>
    public static int PropertyOf(string name) => name switch
    {
        "prop_num_demon_gem" => 2016, "prop_num_demon_gem_2" => 2017,
        _ => name.StartsWith("prop_num_gem_", StringComparison.Ordinal) && int.TryParse(name["prop_num_gem_".Length..], out int n) && n is >= 1 and <= 41 ? 501 + n : 0,
    };

    public static IReadOnlyDictionary<int, Rune> All => Gems.Runes;
    public static Rune? Of(int id) => All.GetValueOrDefault(id);
    /// <summary>The rune a collection is, by the number of the collection.</summary>
    public static int WithCollection(int collection) => All.FirstOrDefault(r => r.Value.Collection == collection).Key;

    /// <summary>What the everyday ones change, a share each. Their programs set the client's properties, the rules outside of fights look at them.</summary>
    public const string BetterMedicine = "prop_num_add_enhance_med_effect", BetterFood = "prop_num_add_enhance_food_atk", MoreFromKills = "prop_num_rat_kill_exp", FasterGathering = "prop_num_rat_collect_time_reduce";

    // In the socket list of a piece a rune is a number below zero, so that it is never taken for a gem: the rune and its level
    const int Step = 100;
    public static int Code(int id, int level) => -(id * Step + level);
    public static (int Id, int Level, Rune Rune)? In(int code) => code < 0 && Of(-code / Step) is { } r && -code % Step is >= 1 and var level && level <= r.Levels.Length ? (-code / Step, level, r) : null;

    /// <summary>Whether it goes into this socket (from 0) of the piece, by the rules of the client's CanSocketSeniorGem.</summary>
    public static bool Fits(int id, int tid, int socket) => Of(id) is { } r && socket >= 0 && Gems.SocketsOf(tid) is var all && socket < all.Length && (all[socket] & 1L << r.Type) != 0;

    /// <summary>What the runes in the worn pieces make of the properties, for a character of this class and level: property to value.</summary>
    public static SortedDictionary<int, double> Gains(IEnumerable<(int Tid, string Gems)> worn, int vocation, int level)
    {
        var found = new List<(int Id, int Level, Rune Rune)>();
        foreach (var (tid, gems) in worn)
        {
            if (!gems.Contains('-')) continue;
            int[] all = Gems.Parse(gems);
            for (int n = 0; n < all.Length; n++)
                if (In(all[n]) is { } r && Fits(r.Id, tid, n) && Items.Of(tid) is { } t && (r.Rune.Slots & t.Slots & -t.Slots) != 0 && (r.Rune.Vocations & 1 << vocation) != 0
                    && r.Rune.Levels[r.Level - 1] is var rule && rule.Allows(vocation, level, Equips.Of(tid)?.Level ?? 0)) found.Add(r);
        }
        var sum = new SortedDictionary<int, double>();
        foreach (var same in found.GroupBy(r => r.Id))
            foreach (var r in same.OrderByDescending(r => r.Level).Take(Math.Max(1, same.First().Rune.AtOnce)))
                sum[r.Rune.Property] = sum.GetValueOrDefault(r.Rune.Property) + r.Rune.Amounts[Math.Min(r.Level, r.Rune.Amounts.Length) - 1];
        return sum;
    }

    /// <summary>
    /// What the programs find in the property. For most runes each level has four bits of its own in one number, so that the client can add up several pieces and still know the highest level
    /// (GetMaxPropValue in combat/combat_interface counts them). The two against demons have the level itself.
    /// </summary>
    public static double ForPrograms(int property, double level) => property is > 501 and < 543 && level >= 1 ? Math.Pow(16, Math.Min(level, 16) - 1) : level;

    /// <summary>Whose programs look at these properties.</summary>
    public static int[] PassivesOf(IEnumerable<int> properties) => [.. properties.SelectMany(p => All.Values.Where(r => r.Property == p)).Select(r => r.Passive).Where(p => p != 0).Distinct().Order()];
}
