namespace CloudriseReborn;

using Table = Dictionary<object, object?>;

/// <summary>What clothes and mounts are worth in the wardrobe, see <see cref="Charm"/>.</summary>
static partial class Content
{
    static void WriteCharm(Source from) => Write(Charm.FileName, Optional<Charm.File>("The worth of the wardrobe", new([], [], [], []), () =>
    {
        var t = from.Tables;
        // The rewards stand as {[sum] = "1_9160"}, the sums as numbers
        var awards = new SortedDictionary<int, int>((Sub(t.GetValueOrDefault("charming_awards"), "map") ?? []).Where(m => m.Key is long).Select(m => (Sum: (int)(long)m.Key, Item: Thing(m.Value as string)))
            .Where(m => t["items"].ContainsKey((long)m.Item)).ToDictionary(m => m.Sum, m => m.Item));
        var sets = new SortedDictionary<int, Charm.Step[]>((t.GetValueOrDefault("charming_group")?.Values.OfType<Table>() ?? []).Where(g => g.GetValueOrDefault("enabled") is true).ToDictionary(g => Int(g, "ID"), g =>
            (Charm.Step[])[.. (Sub(g, "levels") ?? []).OrderBy(l => Convert.ToInt32(l.Key)).Select(l => (Table)l.Value!).Select(l => new Charm.Step(Int(l, "total"), Int(l, "charming")))]));
        static SortedDictionary<int, int[]> Worth(IEnumerable<Table> rows, string id) => new(rows.Where(x => Num(x, "charming_degree") > 0 || Int(x, "charming_group") > 0)
            .GroupBy(x => Int(x, id)).ToDictionary(g => g.Key, g => (int[])[(int)Num(g.First(), "charming_degree"), Int(g.First(), "charming_group")]));
        var file = new Charm.File(awards, sets, Worth(t["exteriors"].Values.OfType<Table>(), "tid"), Worth(t["collection"].Values.OfType<Table>().Where(x => Int(x, "klass") == Mounts.Kind), "ID"));
        Program.Log($"Wardrobe: {file.Clothes.Count} clothes and {file.Mounts.Count} mounts are worth something, {sets.Count} sets, {awards.Count} rewards");
        return file;
    }));
}
