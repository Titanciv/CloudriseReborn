namespace CloudriseReborn;

/// <summary>
/// The worth of what an account has collected to wear and to ride (容仪值). Every piece adds some, a set of them adds more, and at certain sums the wardrobe gives a thing. The client shows it in
/// addons/ShoppingMall/Armoire and has the tables charming_awards and charming_group, so all numbers are its own.
/// </summary>
static class Charm
{
    public const string FileName = "charm.json";
    /// <summary>Properties: the sum, the rewards that were taken ({[sum] = thing}), and how many pieces of each set are there.</summary>
    public const int Sum = 14, Taken = 390, Pieces = 392;
    /// <summary>Client: the reward for this sum, please.</summary>
    public const int Take = 41;

    /// <summary>So many pieces of a set give so much on top.</summary>
    public sealed record Step(int Pieces, int Worth);
    /// <summary>Clothes and Mounts: what a piece is worth, and the set it belongs to or 0.</summary>
    public sealed record File(SortedDictionary<int, int> Awards, SortedDictionary<int, Step[]> Sets, SortedDictionary<int, int[]> Clothes, SortedDictionary<int, int[]> Mounts);

    static readonly Lazy<File> _data = new(() => Content.Bytes(FileName) is null ? new([], [], [], []) : Content.Load<File>(FileName));
    internal static File? ForTest;
    public static File Data => ForTest ?? _data.Value;

    public static (long Sum, SortedDictionary<int, int> Pieces) Of(IEnumerable<int> clothes, IEnumerable<int> mounts)
    {
        var pieces = new SortedDictionary<int, int>();
        long sum = 0;
        foreach (var piece in clothes.Select(Data.Clothes.GetValueOrDefault).Concat(mounts.Select(Data.Mounts.GetValueOrDefault)))
            if (piece is [var worth, var set])
            {
                sum += worth;
                if (Data.Sets.ContainsKey(set)) pieces[set] = pieces.GetValueOrDefault(set) + 1;
            }
        return (sum + pieces.Sum(p => Data.Sets[p.Key].Where(s => s.Pieces <= p.Value).Sum(s => (long)s.Worth)), pieces);
    }
}
