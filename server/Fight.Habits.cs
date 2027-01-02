namespace CloudriseReborn;

/// <summary>
/// Enemies whose fight the table of the original server describes (ai_data, see <see cref="Origin.Habit"/>) and that have no file of their own. They have a usual attack, and skills that come so long after the beginning
/// and then again and again: on whom the table says, from a certain distance, between two shares of health, with or without a buff. Of several that are ready the first one in the table comes. Some have another skill
/// that follows at once.
/// </summary>
sealed partial class Fight
{
    const int TriesAgain = 1000; // milliseconds until a skill whose chance has failed is tried again

    Origin.Habit? HabitOf(Enemy e)
    {
        if (!e.HabitKnown) (e.Habit, e.HabitKnown) = (e.Npc.Dummy ? null : Origin.HabitOf(e.Npc.Tid, e.Npc.Fights), true);
        return e.Habit is { Basic: not 0 } or { Skills.Length: > 0 } ? e.Habit : null;
    }

    /// <summary>The same for the blows themselves. Null if the content does not say what any of his skills does, then he strikes as somebody the table does not know.</summary>
    Origin.Habit? BlowsOf(Enemy e) => HabitOf(e) is { } habit && (habit.Basic < 0 || Described(habit.Basic) || habit.Skills.Any(s => Described(s.Skill))) ? habit : null;
    static bool Described(int skill) => skill is > 0 and not JarOfPoison && (Combat.HitsOf(skill) is not null || Combat.TimeOf(skill) is not null);
    /// <summary>The usual attack of enemy 5406 in the Imperial Garden calls a jar that bursts. It does nothing here yet, so he strikes the way he did before.</summary>
    const int JarOfPoison = 400158;

    /// <summary>What he does next by the table: a skill and on whom. Null if the usual attack is next, which needs his target close enough.</summary>
    (Combat.Attack Attack, (long Pid, Place At, double Way) Target)? ByHabit(Enemy e, Origin.Habit habit, Combat.Attack[] own, (long Pid, Place At, double Way) target, long now)
    {
        if (e.Ready is null || e.ReadyLife != e.Deaths) (e.Ready, e.ReadyLife, e.Chained) = ([.. habit.Skills.Select(s => now + s.First)], e.Deaths, null);
        double part = e.Hp / e.MaxHp * 100;
        for (int i = 0; i < habit.Skills.Length; i++)
        {
            var s = habit.Skills[i];
            int chance = s.Chance;
            bool follows = e.Chained is { } chain && chain.Place == s.Place && now >= chain.From && now < chain.From + 2 * TriesAgain;
            if (follows) chance = e.Chained!.Value.Chance;
            else if (e.Ready[i] > now) continue;
            if (s.Asks || chance <= 0 || part < s.Over || part > s.Below || s.Own.Any(b => Buffs.Has(e.Npc.Uid, Math.Abs(b)) != b > 0)) continue;
            if (Chosen(e, s.Whom, target) is not { } goal || goal.Way < s.From || s.To > 0 && goal.Way > s.To || s.Theirs.Any(b => Buffs.Has(goal.Pid, Math.Abs(b)) != b > 0)) continue;
            if (Random.Shared.Next(100) >= chance) { e.Ready[i] = Math.Max(e.Ready[i], now + TriesAgain); continue; }
            e.Ready[i] = now + Math.Max(s.Rest, TriesAgain);
            e.Chained = s.Then is [[var next, var after, var likely], ..] ? (next, now + after, likely) : null;
            return (Scripted(own, s.Skill), goal);
        }
        return null;
    }

    /// <summary>
    /// The words of the table for a target: now, self, near, far, random and its kinds (_tank, _dps, _heal, _melee, _ranger, each with _no_now or _no_tank). Somebody who is alone is meant by all of them. Null for words
    /// about his own side (hp_min_team, father), nothing here knows yet what those skills do.
    /// </summary>
    (long Pid, Place At, double Way)? Chosen(Enemy e, string whom, (long Pid, Place At, double Way) now)
    {
        if (whom is "" or "now" or "self") return now;
        if (whom.Contains("team") || whom is "father" or "custom") return null;
        var all = Fighters(e).Select(pid => (Pid: pid, At: where(pid))).Where(p => p.At is not null).Select(p => (p.Pid, At: p.At!, Way: Way(e.Npc, p.At!.X, p.At!.Y))).ToArray();
        if (all.Length == 0) return now;
        (int Role, bool Shoots) Kind(long pid) => _people.GetValueOrDefault(pid) is { } p ? (Combat.RoleOf(p.Vocation, p.Mastery), Combat.Shoots(p.Vocation, p.Mastery)) : (Combat.Damager, false);
        var words = whom.Split('_');
        var some = all.Where(p => Kind(p.Pid) is var (role, shoots)
            && (!whom.Contains("no_now") || p.Pid != now.Pid) && (!whom.Contains("no_tank") || role != Combat.Tank) && (!whom.StartsWith("random_tank", StringComparison.Ordinal) || role == Combat.Tank)
            && (!words.Contains("heal") || role == Combat.Healer) && (!words.Contains("dps") || role == Combat.Damager) && (!words.Contains("melee") || !shoots) && (!words.Contains("ranger") || shoots)).ToArray();
        if (some.Length == 0) some = all;
        return words[0] switch
        {
            "near" => some.MinBy(p => p.Way), "far" => some.MaxBy(p => p.Way),
            "hp" => words.Contains("min") ? some.MinBy(p => LifeOf(p.Pid)) : some.MaxBy(p => LifeOf(p.Pid)),
            _ => some[Random.Shared.Next(some.Length)],
        };
    }

    /// <summary>
    /// Whether he notices somebody: within Around from every side, farther away only ahead of him, in a fan of so many degrees (the two columns battle_range and alert_range of the table).
    /// </summary>
    static bool Notices(Enemy e, Origin.Habit habit, double x, double y, double way, double keen)
    {
        if (habit.Idle || habit.Sight <= 0) return false;
        if (way < habit.Around * keen) return true;
        if (way >= habit.Sight * keen) return false;
        double off = Math.Abs(((Math.Atan2(y - e.Npc.Y, x - e.Npc.X) * 180 / Math.PI - e.Npc.Face) % 360 + 540) % 360 - 180);
        return off <= habit.Angle / 2.0;
    }
}
