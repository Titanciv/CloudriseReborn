namespace CloudriseReborn;

/// <summary>People who have nothing to do with a player still say their line, see <see cref="Sayings"/>.</summary>
sealed partial class Game
{
    const int BubbleStays = 3000;
    const double SpeaksWithin = 1000;

    async Task<bool> SaysSomething(Connection c, long uid, CancellationToken stop)
    {
        if ((Bystanders.IsOne(uid) ? c.Around.GetValueOrDefault(uid).Who is { } near && WayTo(c.Place, near, Environment.TickCount64) < SpeaksWithin ? near : null : Quests.On(c.Place.Map).FirstOrDefault(n => n.Uid == uid)) is not { } npc || Sayings.Of(npc.Tid) is not { } who) return false;
        long now = Environment.TickCount64;
        if (c.Spoken is var (last, at) && last == uid && now - at < BubbleStays) return true;
        c.Spoken = (uid, now);
        var said = Sayings.Say(npc, who, Sayings.Choose(who, Random.Shared.NextDouble()));
        await c.Send(stop, (int)said[0]!, said[1..]);
        return true;
    }
}
