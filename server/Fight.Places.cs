namespace CloudriseReborn;

/// <summary>
/// Places of a dungeon that do something to whoever is in them. In the original the scripts of the map gave a buff there and took it away again, and nobody has those. But the buffs, what
/// their programs do and on which map they count are the client's.
/// </summary>
sealed partial class Fight
{
    /// <param name="Of">The boss with whom it is over, 0 if it never is.</param>
    /// <param name="Under">For water: only whoever has his feet below this height, and above the other one, which is the ground of the basin.</param>
    internal sealed record Haunt(int Map, int Buff, Arenas.Shape Where, int Of = 0, double Under = double.MaxValue, double Above = double.MinValue);

    /// <summary>
    /// "A target which can be stoned": a red arrow and a red circle where the player stands, a second and a half later a stone. It takes a twentieth of the health of everybody within 3.3 m and
    /// throws them down. The first one comes after one to five seconds, then one every 30 seconds, for each player. The buff only counts on map 1028.
    /// </summary>
    internal const int Stoned = 4210116;

    /// <summary>
    /// "The water of the Yin Spring may not be entered": every second it takes a twentieth of the health, and twenty stacks of the Five Clouds of Evil (4210061) with it. Wu Yeyu gives those with
    /// every blow in her last fight, and at a hundred somebody loses his mind. Her page in the dungeon journal says that only this water weakens them.
    /// </summary>
    internal const int YinWater = 4210060;

    /// <summary>
    /// First the way from the palace gate to Mengdu in Yemo City (the owner, 30 December 2026: red areas you had to avoid all along the way, so that you ran into the enemies). It ends where his
    /// own place begins and with him, his soldiers throw the stones. Then the lake around the last place: its surface is 5732 high (maps/d55/elems.xml), the floor in the middle 5740. On the
    /// way down from Mengdu the spring gathers in two more basins, 6187 and 5948 high with the corners the map gives them (the owner, 1 January 2027: whoever stands in there gets hurt too).
    /// </summary>
    internal static readonly Haunt[] Haunts =
    [
        new(1028, Stoned, new(19400, -700, 0, 3900, 7900), 5665), new(1028, YinWater, new(-10400, -14700, 0, 15000, 12000), Under: 5727),
        new(1028, YinWater, Basin((-3280, -8270), (-2771, -7265), (-131, -3857), (2647, -6143), (2179, -9041), (3229, -11935), (1030, -13058), (-1724, -13685), (-1873, -11768), (-2308, -10717), (-2434, -9727)), Under: 6182, Above: 5960),
        new(1028, YinWater, Basin((-4836, -2685), (-852, -3559), (-1811, -7349), (-5272, -8736), (-6338, -7693), (-7170, -6159), (-7558, -5110), (-7133, -4135)), Under: 5943, Above: 5740),
    ];
    static Arenas.Shape Basin(params (double X, double Y)[] corners) => Arenas.Shape.Walked(corners);

    /// <summary>What comes from such a place. Nobody did it, so it hurts everybody alike and helps nobody.</summary>
    static bool IsOfPlace(int buff) => Haunts.Any(h => h.Buff == buff);

    /// <summary>Once a second for each player. Called with the lock held.</summary>
    void SeeHaunts(long pid)
    {
        if (where(pid) is not { } at) return;
        foreach (var of in Haunts.GroupBy(h => h.Buff)) // several places can have the same one
        {
            bool inside = at.Scene != at.Map && !_fallen.ContainsKey(pid) && Environment.TickCount64 >= _spared.GetValueOrDefault(pid) && of.Any(haunt => at.Map == haunt.Map && at.Z < haunt.Under && at.Z > haunt.Above
                && haunt.Where.Holds(at.X, at.Y) && (haunt.Of == 0 || _enemies.Values.Any(e => e.Scene == at.Scene && e.Npc.Tid == haunt.Of && !e.Dead)));
            if (inside == Buffs.Has(pid, of.Key)) continue;
            if (inside) Buffs.Give(pid, of.Key, 1, 0, pid); else Buffs.Remove(pid, of.Key);
        }
    }
}
