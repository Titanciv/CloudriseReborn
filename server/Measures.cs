namespace CloudriseReborn;

/// <summary>
/// How long a boss was meant to last, for how many, and how hard he hits a large group. The tables of the original server say it (npc_numeric and its templates, see <see cref="Original"/>): the seconds of a
/// fight, which part of what a group could do at best it has to do, how many of a group do damage. The ones we can read belong to a later version whose numbers are smaller, so only their relations count
/// here. What they are worth in 2.1 one recording of the western version tells: Wu Yeyu on hard with ten players. Without these tables every boss has the same for each player, see Dungeons.Spawn.
/// </summary>
static class Measures
{
    /// <summary>
    /// Effort: seconds of everything those can do who do damage. Tank: what the tank adds to that, compared to one of them. OnTank, OnOthers: how hard he hits them compared to others of his kind.
    /// Crowd: which of the curves over the number of players he has.
    /// </summary>
    public sealed record Measure(double Effort, double Tank, double OnTank, double OnOthers, int Crowd);
    /// <summary>From one player on: how many of them do damage, what the health is multiplied with, and the blows on a tank and on everybody else.</summary>
    public sealed record Crowd(double[] Damage, double[] Health, double[] OnTank, double[] OnOthers);

    /// <summary>The recording: 61 times the health of his level for each of ten players. In the file of that boss ten players hit at the same strength, so it is the measure for the blows as well.</summary>
    const int KnownBoss = 5663, KnownMode = 3, KnownPlayers = 10;
    const double KnownEach = 61;

    static double At(double[] curve, int players) => curve[Math.Clamp(players, 1, curve.Length) - 1];
    static double Whole(Measure m, Crowd c, int players) => m.Effort * At(c.Health, players) * (At(c.Damage, players) + m.Tank);

    /// <summary>For one boss at one difficulty. Null if the tables are not there or do not know him.</summary>
    public static Fit? Of(int tid, int mode) => Origin.MeasureOf(tid, mode) is var (own, curves) && Origin.MeasureOf(KnownBoss, KnownMode) is var (known, theirs) ? new(own, curves, known, theirs) : null;

    /// <summary>What it comes to for so many players.</summary>
    public sealed record Fit(Measure Own, Crowd Curves, Measure Known, Crowd Theirs)
    {
        /// <summary>How many times the health a boss has for a single player without these tables (<see cref="Dungeons.GroupHealth"/>).</summary>
        public double Health(int players) => Whole(Own, Curves, players) / Whole(Known, Theirs, KnownPlayers) * KnownEach * KnownPlayers / Dungeons.GroupHealth;
        public double OnTank(int players) => Own.OnTank * At(Curves.OnTank, players) / (Known.OnTank * At(Theirs.OnTank, KnownPlayers));
        public double OnOthers(int players) => Own.OnOthers * At(Curves.OnOthers, players) / (Known.OnOthers * At(Theirs.OnOthers, KnownPlayers));
    }
}
