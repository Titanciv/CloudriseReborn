namespace CloudriseReborn;

/// <summary>Where ores and herbs stand.</summary>
static partial class Content
{
    const double NodeFromTravel = 1500, NodeFromPeople = 400, WidestApart = 15_000, ClosestApart = 1_200;

    /// <summary>
    /// The client says which ores and herbs a map has (item_source), not where. So they are spread over everything one can walk to from its travel points, with good distances between them, a few
    /// steps off travel points and people. The first of the list already cover the whole map, the later ones fill the gaps: the server takes as many as its settings say. This is our own choice.
    /// </summary>
    /// <param name="ground">The places of the map one can stand on, and who already stands somewhere.</param>
    static List<float[]> SpreadNodes(int map, IReadOnlyCollection<float[]> ground, IReadOnlyCollection<float[]> stations, IReadOnlyCollection<float[]> people, int most)
    {
        static double Off(float[] a, float[] b) => Math.Sqrt((a[0] - b[0]) * (a[0] - b[0]) + (a[1] - b[1]) * (a[1] - b[1]));
        float[][] open = [.. ground];
        new Random(map).Shuffle(open); // the same each time
        open = [.. open.Where(p => stations.All(s => Off(s, p) >= NodeFromTravel) && people.All(o => Off(o, p) >= NodeFromPeople)).Take(20_000)];
        var chosen = new List<float[]>();
        for (double apart = WidestApart; chosen.Count < most && apart >= ClosestApart; apart *= 0.8)
            foreach (var p in open)
            {
                if (chosen.Count >= most) break;
                if (chosen.All(c => Off(c, p) >= apart)) chosen.Add(p);
            }
        return chosen;
    }

    const double Wades = 80, Deep = 4000;

    /// <summary>The ground of lakes and of the sea is part of the net too: whoever stands there is under water.</summary>
    static bool IsUnderWater(int map, float[] at) => _waters.GetValueOrDefault(map)?.At(at[0], at[1], at[2] + Deep / 2, Deep / 2) is { } surface && surface - at[2] > Wades;

    /// <summary>What one can walk to from the travel points of a map. Without the net of the map: where its enemies live.</summary>
    static List<float[]> GroundAround(Source from, int map, IReadOnlyCollection<float[]> stations)
    {
        var all = new Dictionary<(float, float, float), float[]>();
        if (from.GroundOf(map) is { } net)
            foreach (var s in stations)
                if (!all.Values.Any(p => Math.Abs(p[0] - s[0]) < 300 && Math.Abs(p[1] - s[1]) < 300 && Math.Abs(p[2] - s[2]) < 500)) // most of them are on one net
                    foreach (var (at, _) in net.Around(s, double.MaxValue)) all.TryAdd((at[0], at[1], at[2]), at);
        if (all.Count == 0) foreach (var at in from.Homes.GetValueOrDefault(map, [])) all.TryAdd((at[0], at[1], at[2]), at);
        return [.. all.Values];
    }
}
