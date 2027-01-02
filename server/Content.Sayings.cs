namespace CloudriseReborn;

static partial class Content
{
    /// <summary>
    /// What people say when somebody speaks to them who has nothing to do with them: npc_text of the original, up to three lines with a weight each. Only people the installed client knows and lines it can translate. Their
    /// names come along in its languages, because the chat wants them in words.
    /// </summary>
    static void WriteSayings(Source from)
    {
        var lines = from.Sayings.Where(s => Sub(from.Tables["new_npcs"], (long)s.Key) is { } who && Str(who, "prop_base_name") is { Length: > 5 }).ToDictionary(s => s.Key, s => s.Value);
        var names = lines.Count == 0 ? [] : LocalNames(from, lines.Keys.ToDictionary(tid => tid, tid => Unwrapped(Str(Sub(from.Tables["new_npcs"], (long)tid), "prop_base_name"))));
        Write(Sayings.FileName, new SortedDictionary<int, Sayings.Person>(lines.ToDictionary(l => l.Key, l => new Sayings.Person(names[l.Key][1] is { Length: > 0 } english ? english : names[l.Key][0], l.Value))), true);
        if (lines.Count > 0) Program.Log($"The original server: {lines.Count} people have something to say");
    }

    internal static SortedDictionary<int, Sayings.Line[]> SayingContent(Original tables, Func<string, bool> known)
    {
        var all = new SortedDictionary<int, Sayings.Line[]>();
        foreach (var r in tables.Rows("npc/npc_text.tab"))
        {
            // Without a weight the first line is the usual one
            var lines = Enumerable.Range(1, 3).Select(i => (Text: r[$"interact{i}_text"], Weight: r.Int($"interact{i}_weight", i == 1 ? 10_000 : 0))).Where(l => l.Text != "" && known(l.Text))
                .Select(l => new Sayings.Line(Wrapped(l.Text), Math.Max(1, l.Weight))).ToArray();
            if (r.Int("ID") is > 0 and var tid && lines.Length > 0) all[tid] = lines;
        }
        return all;
    }
}
