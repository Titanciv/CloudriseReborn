using System.Text.Json;

namespace CloudriseReborn;

using Table = Dictionary<object, object?>;

/// <summary>The portals of the open world, as far as their name says where they lead: what they did was written in scripts nobody has.</summary>
static partial class Content
{
    /// <param name="npc">The row of somebody in the installed client.</param>
    /// <param name="names">The Chinese names of the maps of the open world.</param>
    /// <param name="arrive">Where else one arrives on a map, if the original does not say it.</param>
    internal static SortedDictionary<int, Origin.Gate[]> GateContent(Original tables, IReadOnlyDictionary<int, string> names, Func<int, Table?> npc, Func<int, float[]?> arrive)
    {
        var dungeons = tables.Rows("npc/npc_list.tab").Where(r => r["category"].Contains("秘境", StringComparison.Ordinal)).Select(r => r.Int("ID")).ToHashSet(); // these have a place of their own here
        var goals = names.OrderBy(n => n.Key).GroupBy(n => n.Value).ToDictionary(g => g.Key, g => g.First().Key);
        var all = new SortedDictionary<int, Origin.Gate[]>();
        foreach (int map in names.Keys)
        {
            Origin.Gate[] here = [.. from a in tables.ActorsOf(map) where a.Usual && a.Quest == 0 && a.Since == "" && a.Until == "" && !dungeons.Contains(a.Tid)
                let who = npc(a.Tid) where who is not null && Str(who, "prop_base_model_id").StartsWith("portal_", StringComparison.Ordinal) && goals.TryGetValue(GoalOf(Unwrapped(Str(who, "prop_base_name"))), out int to) && to != map
                let goal = goals[GoalOf(Unwrapped(Str(who, "prop_base_name")))] let at = tables.ArrivalFrom(goal, map) ?? arrive(goal) where at is not null select new Origin.Gate(a.Tid, a.At, goal, at)];
            if (here.Length > 0) all[map] = here;
        }
        return all;
    }

    /// <summary>"前往长合山" and "步云洲传送门" name a map, with "to" before it or "portal" behind it.</summary>
    internal static string GoalOf(string name)
    {
        foreach (var to in new[] { "前往", "通往", "返回" }) if (name.StartsWith(to, StringComparison.Ordinal)) { name = name[to.Length..]; break; }
        foreach (var portal in new[] { "传送门", "传送阵" }) if (name.EndsWith(portal, StringComparison.Ordinal)) { name = name[..^portal.Length]; break; }
        return name;
    }
}
