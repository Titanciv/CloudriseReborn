namespace CloudriseReborn;

/// <summary>What somebody does for a quest besides talking and fighting: working on a thing, and using one from the bag. The rules are in Quests.Errands.cs.</summary>
sealed partial class Game
{
    /// <summary>To the client: how somebody moves while he works, a row of its table sing_actions, 0 when he is done. It sets property 1223.</summary>
    const int Moves = 579;

    Task Gesture(Connection c, int scene, int move, CancellationToken stop)
    {
        long pid = Pid(c.Selected!);
        _fight.ToOthers?.Invoke(scene, pid, World.ScriptFrame, Pickle.Pack(Moves, pid, move));
        return c.InWorld ? c.Send(stop, Moves, pid, move) : Task.CompletedTask;
    }

    /// <summary>
    /// The player clicks a thing a quest wants. With the tables of the original that takes as long as it did, with its words on the bar and its movement. One of several is gone for him afterwards for a while, so that he
    /// goes on to the next. False if it is none, or nobody knows how one works on it: then the click is enough, as before.
    /// </summary>
    async Task<bool> WorkOn(Connection c, Quests.State q, long uid, CancellationToken stop)
    {
        if (c.Selected is null || Quests.ToWorkOn(q, c.Place.Map, uid) is not var (npc, goal)) return false;
        var bar = Origin.BarOf(npc.Tid);
        if (bar is null && goal.Count == 1) return false;
        var key = (Pid(c.Selected), uid);
        if (IsPicked(key.Item1, uid)) return true;
        await Cast(c, bar?.Time ?? 0, bar?.Words ?? "Working", async () =>
        {
            if (c.Quests is not { } now || !Holds(c) || Quests.ToWorkOn(now, c.Place.Map, uid) is null) return false;
            await Quests.Interact(c, now, uid, CancellationToken.None);
            if (goal.Count > 1 && Quests.ToWorkOn(now, c.Place.Map, uid) is not null)
            {
                _used[key] = Environment.TickCount64 + (long)(Config.Now.Crafting.RegrowSeconds * 1000);
                if (c.Hide(uid)) c.Post(World.SyncLeave, World.Leave([uid]));
            }
            else foreach (var n in Quests.On(c.Place.Map).Where(n => goal.Tids.Contains(n.Tid))) _used.TryRemove((key.Item1, n.Uid), out _); // the next quest may want the same ones
            await SaveQuests(c, CancellationToken.None);
            return true;
        }, stop, move: bar?.Move ?? 0);
        return true;
    }

    /// <summary>The player uses a thing a quest has lent him, in his bag or beside the line of the quest. False if it is none of those.</summary>
    async Task<bool> UseLent(Connection c, int place, int slot, CancellationToken stop)
    {
        if (c.Quests is not { } q || c.Items is not { } bag || bag.At(place, slot)?.Tid is not { } tid || !Quests.IsLent(tid)) return false;
        bag.Refuse(place, slot); // whatever happens, the client waits for an answer
        await ItemNews(c, stop);
        if (Quests.UsesOf(q, tid).Select(u => u.Goal).FirstOrDefault() is not { } goal) { await Tell(c, "You do not need this right now.", stop); return true; }
        var tool = Origin.ToolOf(tid);
        if (!Here()) { await Tell(c, "This is not the right place for it.", stop); return true; }
        await Cast(c, tool?.Bar.Time ?? 0, tool?.Bar.Words ?? "Working", async () =>
        {
            if (c.Quests is not { } now || c.Items is not { } mine || !Holds(c) || !Here() || mine.Count(tid) == 0) return false;
            if (Quests.UsesOf(now, tid).Select(u => ((int Id, int Index)?)(u.Id, u.Index)).FirstOrDefault() is not { } use) return false;
            if (tool is { Spent: > 0 } && !mine.Remove(tid, tool.Spent)) return false;
            await Quests.Used(c, now, use.Id, use.Index, CancellationToken.None);
            await SaveQuests(c, CancellationToken.None);
            return true;
        }, stop, move: tool?.Bar.Move ?? 0);
        return true;

        // Where the original allowed it, or where the quest leads
        bool Here()
        {
            if (tool is { Map: not 0 } && tool.Map != c.Place.Map || goal.Area is not null && !(goal.Map == c.Place.Map && Quests.IsAt(goal, c.Place))) return false;
            int[] whom = tool is { Whom.Length: > 0 } ? tool.Whom : goal.Tids;
            var people = Quests.On(c.Place.Map).Where(n => whom.Contains(n.Tid)).ToArray();
            return people.Length == 0 || people.Any(n => IsNear(c.Place, n));
        }
    }
}
