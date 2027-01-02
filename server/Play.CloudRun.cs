namespace CloudriseReborn;

/// <summary>
/// 斗云飘风, Through the Clouds and the Storm (search 85, map 1018): everybody runs and jumps over a field of rocks above the clouds and collects balls of experience, whoever is there first has them.
/// The places of the 189 balls and their four colors come from the tables of the original. What each of them is worth and how long it lasts are our own.
/// </summary>
sealed class CloudRun : Play
{
    internal static Modes.Mode? Mode() => Modes.FromClient("clouds", 85, "Through the Clouds and the Storm", () => new CloudRun(), alone: true);

    /// <summary>The kinds of balls with their points: brown, blue, purple, large.</summary>
    static readonly Dictionary<int, int> Worth = new() { [1503] = 1, [1502] = 3, [1501] = 5, [1500] = 10 };
    const double Reach = 300;
    int _left;

    public override Modes.Board? Board => Modes.Parkour;
    public override bool Fits(int map) => BallsOf(map).Any() && Origin.Of(map)?.Arrive is not null;
    static IEnumerable<Origin.Someone> BallsOf(int map) => (Origin.Of(map)?.Folk ?? []).Where(f => Worth.ContainsKey(f.Tid));

    public override Place Start(Game.Contestant p)
    {
        float[] at = Origin.Of(Of.Map)!.Arrive!;
        int seat = Array.IndexOf(Of.Players, p);
        double aside = (seat + 1) / 2 * 150 * (seat % 2 == 0 ? 1 : -1), turn = (at[3] + 90) * Math.PI / 180;
        return new(Of.Map, at[0] + aside * Math.Cos(turn), at[1] + aside * Math.Sin(turn), at[2], at[3]);
    }

    public override void Prepare()
    {
        foreach (var ball in BallsOf(Of.Map)) if (Of.Put(ball.Tid, ball.At) != 0) _left++;
        Of.Tell("Collect as many balls as you can. Blue ones count three times, purple ones five times and the large ones ten times");
    }

    public override void Tick(long now)
    {
        foreach (var p in Of.Playing)
            foreach (var (id, tid, _) in Of.Around(p, Reach).ToArray())
            {
                p.Points += Worth.GetValueOrDefault(tid);
                Of.Away(id);
                _left--;
            }
    }

    public override bool IsDecided => _left == 0;
}
