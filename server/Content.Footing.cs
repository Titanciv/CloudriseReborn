namespace CloudriseReborn;

static partial class Content
{
    /// <summary>
    /// Which numbers the heights of the maps hold that somebody has to make firm, see <see cref="Footing"/>. Only the parts are known that were read for something else: where people, enemies and water are.
    /// </summary>
    static void WriteFooting(Source from)
    {
        var all = new SortedDictionary<int, SortedDictionary<int, Footing.Span>>();
        foreach (var (map, numbers) in from.Numbers)
            if (numbers.Count > 0) all[map] = new(numbers.ToDictionary(n => n.Key, n => new Footing.Span(n.Value.Box, n.Value.Tiles.Count, Math.Round((double)n.Value.Thin / n.Value.All, 2), Math.Round((double)n.Value.Free / n.Value.All, 2))));
        Write(Footing.FileName, all, dense: true);
        Program.Log($"Floors and walls that can be switched: {all.Values.Sum(n => n.Count)} on {all.Count} maps, {all.Values.Sum(n => n.Values.Count(s => s.Carries))} of them carry somebody who would fall without them");
    }
}
