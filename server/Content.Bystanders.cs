namespace CloudriseReborn;

using Table = Dictionary<object, object?>;

/// <summary>Picks those of the original who only belong to the life of a place, see <see cref="Bystanders"/>.</summary>
static partial class Content
{
    /// <summary>
    /// The folders in which the original kept people, animals and things. Those of events, games and dungeons lie in others and come and go with a script. Plain: for the streets of any town, or named atmosphere (氛围).
    /// The rest belongs to a place and mostly to a story there.
    /// </summary>
    static Dictionary<int, bool> EverydayKinds(Original tables)
    {
        var kinds = new Dictionary<int, bool>();
        foreach (var r in tables.Rows("npc/npc_list.tab"))
            if (r.Int("ID") > 0 && r["category"] is var folder && folder.Split('\\')[0] is "Common" or "通用" or "通用简化npc") kinds[r.Int("ID")] = !folder.StartsWith("Common", StringComparison.Ordinal) || folder.Contains("氛围", StringComparison.Ordinal);
        return kinds;
    }

    /// <summary>Ores and herbs have places of their own here (collect_), portals lead nowhere without a script, and whoever has no body is there for the programs.</summary>
    static bool HasBody(Table who) => Str(who, "prop_base_model_id") is { Length: > 0 } model && !model.StartsWith("nil", StringComparison.Ordinal) && !model.StartsWith("collect_", StringComparison.Ordinal) && !model.StartsWith("portal_", StringComparison.Ordinal);

    /// <summary>He is there for everybody and all the time, or whenever one of the festivals is that come back every year, and nobody can fight him.</summary>
    static bool IsEveryday(Original.Actor a, Table who, Dictionary<int, bool> kinds) => a.Usual && a.Quest == 0 && (a.Since == "" && a.Until == "" || Festivals.KeyOf(a.Since) is { } key && Festivals.Known.Any(f => f.Key == key)) && a.Modes.Length == 0 && kinds.ContainsKey(a.Tid) && HasBody(who) && !IsFought(who);
}
