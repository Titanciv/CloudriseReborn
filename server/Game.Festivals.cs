namespace CloudriseReborn;

/// <summary>Tells everybody who asks which festival is on, see <see cref="Festivals"/>.</summary>
sealed partial class Game
{
    async Task<bool> FestivalCommand(Connection c, string line, CancellationToken stop)
    {
        if (!line.Trim().Equals("!festivals", StringComparison.OrdinalIgnoreCase)) return false;
        if (!Allowed(c, c.Watch.Lines.Take(), "too many chat lines")) return true;
        foreach (var said in Festivals.Told(DateTime.Now)) await Tell(c, said, stop);
        return true;
    }
}
