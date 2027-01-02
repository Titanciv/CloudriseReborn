namespace CloudriseReborn;

/// <summary>
/// Things a boss calls that have a name and health, but no model of their own in the tables. The scripts of the original drew them with an effect, and those are not part of the client. Which effect belongs to
/// which thing is set by hand, from the files the effects are made of.
/// </summary>
sealed partial class Fight
{
    const int EndEffect = 516;
    const string DrawnAs = "look"; // the name by which the client finds the effect again
    const long DrawnFor = 60_000; // ends with the thing, this is only for the case that nobody hears of that

    static readonly Dictionary<int, string> Drawn = new()
    {
        // Ajin in the Bloodthirsty Vineyard throws his own axe and two false ones. They stick in the ground until they burst, the real one hits much harder. Three of the boss's effects show an axe that does not fly,
        // one of them with a ray of light and a mark on the ground: that is the real one, as far as we can tell.
        [14639] = "npc/boss_hhaj_bullet004", [14640] = "npc/boss_hhaj_bullet003",
    };

    void Draw(Enemy e)
    {
        if (Drawn.TryGetValue(e.Npc.Tid, out var effect))
            messageToViewers(e.Scene, e.Npc.Uid, [(long)ShowEffect, e.Npc.Uid, effect, 1L, DrawnAs, 4L, 1000L, 6L, DrawnFor, 10L, (double)e.Npc.X, 11L, (double)e.Npc.Y, 12L, (double)e.Npc.Z, 17L, 1.0]);
    }

    void Erase(Enemy e) { if (Drawn.ContainsKey(e.Npc.Tid)) messageToViewers(e.Scene, e.Npc.Uid, [(long)EndEffect, e.Npc.Uid, DrawnAs]); }
}
