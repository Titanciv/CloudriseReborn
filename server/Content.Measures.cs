using System.Globalization;

namespace CloudriseReborn;

using Table = Dictionary<object, object?>;

static partial class Content
{
    const int LargestCrowd = 20;
    /// <summary>How many of a small group do damage, by the template of the original for one player on. The others only begin with five or ten.</summary>
    static readonly double[] SmallGroup = [1, 1.5, 2, 2.5, 3, 4, 4.5, 5, 5.5, 6];

    /// <summary>
    /// What was planned for each boss, see <see cref="Measures"/>. A row names a template and only says what is different: seconds and numbers of players in place of the template's (-1: the template's), shares and
    /// factors multiply them. A template has rows for some levels, each counts up to the next one.
    /// </summary>
    internal static (SortedDictionary<long, Measures.Measure> All, Measures.Crowd[] Crowds) MeasureContent(Original tables, Func<int, bool> boss)
    {
        const string Folder = "npc/numeric_tpl/";
        var manage = tables.Rows(Folder + "tpl_manage.tab").Where(r => r["tpl_name"] != "").GroupBy(r => r["tpl_name"], StringComparer.Ordinal).ToDictionary(g => g.Key, g => g.First(), StringComparer.Ordinal);
        var read = new Dictionary<string, Original.Row[]>(StringComparer.Ordinal);
        Original.Row[] Rows(string name) => read.TryGetValue(name, out var rows) ? rows : read[name] = tables.Rows(Folder + name + ".tab");
        static double? Said(Original.Row r, string column) => r.Has(column) && r.Num(column) is var n && n != -1 ? n : null;
        static double Factor(Original.Row r, string column) => Said(r, column) ?? 1;
        static Original.Row? UpTo(IEnumerable<Original.Row> rows, string column, double level)
        {
            Original.Row? best = null, least = null;
            foreach (var r in rows)
            {
                if (!r.Has(column)) continue;
                double at = r.Num(column);
                if (least is null || at < least.Value.Num(column)) least = r;
                if (at <= level && (best is null || at >= best.Value.Num(column))) best = r;
            }
            return best ?? least;
        }

        var found = new SortedDictionary<long, Measures.Measure>();
        var crowds = new List<Measures.Crowd>();
        var numbers = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var r in tables.Rows("npc/npc_numeric.tab"))
        {
            int tid = r.Int("ID");
            if (tid <= 0 || !boss(tid) || !manage.TryGetValue(r["prop_num_npc_tpl"], out var managed)) continue;
            double level = Said(r, "prop_num_npc_tpl_lv") ?? UpTo(Rows(managed["tpl_lv_file"]), "lv", r.Num("prop_base_lv_ini", 1))?.Num("prop_num_base_tpl_lv") ?? 1;
            if (UpTo(Rows("tpl_npc/" + r["prop_num_npc_tpl"]).Where(t => t["intensity"] == "BOSS"), "tpl_lv", level) is not { } templ || UpTo(Rows("tpl_base/" + managed["tpl_base_file"]), "tpl_lv", level) is not { } worth) continue;
            double Share(string what) => Factor(r, "prop_num_prior_" + what) * Factor(templ, "prop_num_tpl_" + what);
            double? Number(string what) => Said(r, "prop_num_prior_" + what) ?? Said(templ, "prop_num_tpl_" + what);
            // More than twice of what a group can do in the time (the Obsidian Giant Mosquito has four times) belongs to something in the fight that nobody has found yet. Without it he would never fall
            double effort = (Number("time") ?? 0) * Share("k_endure") * (Share("k_hp_max") * Share("k_endure") > 2.5 ? 1 : Share("k_hp_max"));
            if (effort is not (> 0 and < 100_000)) continue;
            double tank = worth.Num("prop_num_base_dps_dps") is > 0 and var each ? (Number("t") ?? 0) * Math.Max(0, worth.Num("prop_num_base_dps_t")) / each : 0;
            string[] said = [templ["prop_num_tpl_dps_variable"], templ["prop_num_tpl_hp_vaviable"], .. new[] { "damage_t_vaviable", "damage_dps_vaviable" }.Select(c => r.Own("prop_num_prior_" + c) is { Length: > 0 } own ? own : templ["prop_num_tpl_" + c])];
            string key = string.Join('|', said);
            if (!numbers.TryGetValue(key, out int crowd))
            {
                numbers[key] = crowd = crowds.Count;
                crowds.Add(new(CurveOf(said[0], SmallGroup), CurveOf(said[1], null), CurveOf(said[2], null), CurveOf(said[3], null)));
            }
            found[((long)r.Int("difficulty") << 32) + tid] = new(Math.Round(effort, 2), Math.Round(tank, 4), Share("damage_t_coef"), Share("damage_dps_coef"), crowd);
        }
        return (found, [.. crowds]);
    }

    /// <summary>"5=3;6=4;10=7" for every number of players from 1 on. Below the first one it goes on like the other curve, or stays the same, above the last one it stays or grows with the players.</summary>
    internal static double[] CurveOf(string cell, double[]? below)
    {
        var known = new SortedDictionary<int, double>();
        foreach (string pair in cell.Split(';', StringSplitOptions.RemoveEmptyEntries))
            if (pair.Split('=') is [var n, var value] && int.TryParse(n, out int players) && players is >= 1 and <= LargestCrowd && double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out double v) && v > 0) known[players] = v;
        if (known.Count == 0) known[1] = 1;
        var (first, last) = (known.Keys.First(), known.Keys.Last());
        double Small(int n) => below is null ? 1 : below[Math.Min(n, below.Length) - 1];
        return [.. Enumerable.Range(1, LargestCrowd).Select(n => Math.Round(n < first ? known[first] * Small(n) / Small(first)
            : n > last ? known[last] * (below is null ? 1 : n / (double)last) : known.Last(k => k.Key <= n).Value, 4))];
    }
}
