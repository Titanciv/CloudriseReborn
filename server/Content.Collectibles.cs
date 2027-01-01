using System.Text.Json;
using Table = System.Collections.Generic.Dictionary<object, object?>;

namespace CloudriseReborn;

/// <summary>The collections of the client and which items hold them. Those that lie hidden in the world are in Content.Hidden.cs.</summary>
static partial class Content
{
    /// <summary>The last step of the quests about the assassins, and the token they give (影煞追魂令).</summary>
    const int AssassinToken = 1348, AssassinQuest = 3629;

    /// <summary>The collection an item is about, 0 if this server does not have it: "134", "134#2" for a level, "219#100" for experience.</summary>
    static (int Id, int Level, int Experience) CollectionOf(Dictionary<string, Table> t, Table? effects)
    {
        static int[] Parts(string s) => [.. s.Split('#').Select(x => int.TryParse(x, out int n) ? n : 0)];
        bool Known(int id) => Sub(t["collection"], (long)id) is { } x && IsCollectible(x) && !Collectibles.IsApart(id);
        if (Parts(Str(effects, "Effect_collection")) is [> 0 and var plain, ..] && Known(plain)) return (plain, 0, 0);
        if (Parts(Str(effects, "Effect_collection_levelup")) is [> 0 and var raised, > 1 and var level] && Known(raised)) return (raised, level, 0);
        if (Parts(Str(effects, "Effect_collection_add_exp")) is [> 0 and var fed, > 0 and var experience] && Known(fed)) return (fed, 0, experience);
        return default;
    }

    /// <summary>The items that hold a rune have no effect but three numbers: the collection, the level it begins with, and what it is worth for somebody who is further.</summary>
    static (int Id, int Level, int Experience) RuneOf(Dictionary<string, Table> t, Table item) =>
        Int(item, "klass") == RuneItems && Sub(item, "extra_values") is { } x && int.TryParse(Str(x, 1L), out int id) && int.TryParse(Str(x, 2L), out int level) && int.TryParse(Str(x, 3L), out int worth)
            && level > 0 && worth > 0 && Sub(t["collection"], (long)id) is { } kept && IsCollectible(kept) ? (id, level, worth) : default;
    const int RuneItems = 16; // klass

    /// <summary>A box with runes, or what it takes to put them in.</summary>
    static bool IsForRunes(Dictionary<string, Table> t, Table item)
    {
        string tells = Str(item, "tips_desc");
        return tells.Contains("蕴灵") && (tells.Contains("选择") || tells.Contains("镶嵌"));
    }

    /// <summary>The passives behind the properties of the runes.</summary>
    static IEnumerable<int> RunePassives(Dictionary<string, Table> t) => t["prop_passive"].Where(p => p.Key is string name && Runes.PropertyOf(name) != 0 && p.Value is long).Select(p => (int)(long)p.Value!);

    /// <summary>Those the window shows. The ones from version 3000 on were never opened here.</summary>
    static bool IsCollectible(Table x) => x.GetValueOrDefault("ui_show") is true && Int(x, "version_num") < Unreleased && Sub(x, "hierarchy") is { Count: > 0 }
        && (Int(x, "klass") is Collectibles.Curio or Collectibles.Toy or Collectibles.Book or Collectibles.Tool || Int(x, "ID") == Collectibles.Brush);

    static void WriteCollections(Source from)
    {
        var t = from.Tables;
        var all = new SortedDictionary<int, Collectibles.Entry>();
        foreach (var x in t["collection"].Values.OfType<Table>().Where(IsCollectible))
        {
            int id = Int(x, "ID");
            if (Collectibles.IsApart(id)) continue;
            var levels = Sub(x, "hierarchy")!.Where(l => l.Key is long && l.Value is Table).OrderBy(l => (long)l.Key).Select(l => (Table)l.Value!).ToArray();
            all[id] = new(Unwrapped(Str(levels[0], "name")), Int(x, "klass"), [.. levels.Select(l => Int(l, "exp_demand"))], Int(x, "vocation_restriction"), x.GetValueOrDefault("share") is true, x.GetValueOrDefault("auto_level_up") is true);
        }

        var hidden = HiddenThings(from, all);
        var taught = new SortedDictionary<int, int[]>
        {
            // One for each class, named after the mirror
            [Collectibles.Mirror] = [.. t["quest_name"].Values.OfType<Table>().Where(q => Unwrapped(Str(q, "name")).StartsWith("遥夜悬梦鉴·")).Select(q => Int(q, "ID")).Order()],
            [AssassinToken] = [AssassinQuest],
        };
        Write("collections.json", new Collectibles.File(all, hidden, taught), true);
        Program.Log($"{all.Count} collections, {all.Values.Count(e => e.Shared)} of them for the whole account, {hidden.Count} hidden in the world");
    }
}
