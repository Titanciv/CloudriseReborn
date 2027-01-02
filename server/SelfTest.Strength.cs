using System.Buffers.Binary;

namespace CloudriseReborn;

/// <summary>
/// How much damage each class does with a full set of one level of equipment, by a player who simply uses the strongest skill that is ready. Not a test, it only says what it sees: the health
/// of bosses and the balance of the classes need a measure. Ask for it by name, --selftest staerke:120 or staerke:120,270.
/// </summary>
static partial class SelfTest
{
    sealed record Showing(int Vocation, int Mastery, int Gear, int Talents, bool Patient, double Attack, double Health, double Each, string Most);

    static async Task<bool> StrengthPart(string part)
    {
        if (Library.Open() is not { } library) { Console.WriteLine("No programs, nothing to measure"); return true; }
        int[] gears = part.Contains(':') ? [.. part.Split(':')[1].Split(',').Select(int.Parse)] : [120, 270];
        int seconds = int.TryParse(Environment.GetEnvironmentVariable("SECONDS_EACH"), out int s) ? s : 90;
        var all = new List<Task<Showing>>();
        foreach (int gear in gears)
            for (int v = 0; v < 10; v++)
                for (int m = 1; m <= 2; m++)
                    if (Combat.HasMastery(v, m) || m == 1 && !Combat.HasMastery(v, 2))
                        for (int talents = 1; talents <= 3; talents++)
                            foreach (bool patient in new[] { false, true })
                            {
                                var (a, b, c) = (v, m, talents);
                                all.Add(Task.Run(() => Measure(library, a, b, gear, c, patient, seconds)));
                            }
        var got = await Task.WhenAll(all);
        foreach (var g in got.GroupBy(x => (x.Gear, x.Vocation, x.Mastery)).Select(g => g.MaxBy(x => x.Each)!).OrderBy(x => x.Gear).ThenByDescending(x => x.Each))
            Console.WriteLine($"MESS {g.Gear} class {g.Vocation} way {g.Mastery} role {Combat.RoleOf(g.Vocation, g.Mastery)}: {g.Each:0} a second = {g.Each / g.Attack:0.00} x attack {g.Attack:0}, health {g.Health:0}, talents {g.Talents}{(g.Patient ? ", long ones first" : "")}: {g.Most}");
        return true;
    }

    static async Task<Showing> Measure(Library library, int vocation, int mastery, int gear, int talents, bool patient, int seconds)
    {
        const long pid = 1, foe = 5_000_950;
        Place at = new(5, 0, 0, 0, 0);
        int level = gear < 75 ? 73 : gear < 165 ? 100 : Levels.Last;
        var purse = new Resources(vocation, mastery == 2);
        purse.Fill();
        var worn = Outfits.Of(vocation, mastery - 1, gear).Select(p => (p.Key, p.Value, (IEnumerable<Equips.Value>)[.. Equips.Draw(p.Value) is var (basic, random) ? basic.Concat(random) : []])).ToArray();
        var stats = new Stats(vocation, level, worn, way: mastery - 1);
        var choices = new LuaTable();
        foreach (var c in Combat.ChoicesOf(vocation)) choices.Set((long)c.Id, (long)Math.Min(talents, c.Options.Length));
        var chosen = new LuaTable().Set((long)Combat.Mastery, (long)mastery - 1).Set((long)Combat.Chosen, new LuaTable().Set((long)mastery, new LuaTable().Set(1L, choices)));
        var perks = new Perks(Combat.PassivesOf(vocation, chosen, new(level, true, new HashSet<int>())));
        var by = new Dictionary<int, double>();
        var fight = new Fight((_, _, _, _) => { }, (_, _, m) => { if (m[0] is int and World.CombatResult && m[18] is int effect && m[7] is double and < 0 and var hp) lock (by) by[effect] = by.GetValueOrDefault(effect) - hp; },
            (_, _) => { }, id => id == pid ? at : null, (_, _, _) => { }, _ => stats, _ => purse, (_, _, _) => { }, (_, _, _) => { }, _ => [pid]) { AimOf = _ => foe, OtherRules = new() { Attack = false, Stroll = false } };
        var rests = new Cooldowns();
        fight.Cooling = rests;
        fight.UsePrograms(true, library);
        fight.Know(pid, new("T", vocation, mastery - 1, level, 0, new Dictionary<long, int>(), new LuaTable(), new Dictionary<(int, bool), int>()));
        fight.Learn(pid, perks);
        var post = fight.Add(new(615, foe, 250, 0, 0, 180, []) { Size = 1e12, Dummy = true }, 5);
        using var stop = new CancellationTokenSource();
        var running = fight.Run(stop.Token);
        double Worth(int id) => Combat.HitsOf(id) is { } h ? h.Hits.Sum(x => Math.Max(0, x.Ratio)) : 0;
        var skills = Combat.AllOf(vocation).Where(x => !x.Passive && (x.Mastery == mastery || x.Mastery == 0) && Worth(x.Id) > 0 && Combat.HasTalentFor(vocation, x.Id, chosen)).DistinctBy(x => x.Id)
            .OrderByDescending(x => patient ? perks.Cooldown(x.Id) : 0).ThenByDescending(x => Worth(x.Id)).ToArray();
        // The client puts what follows a skill in its place for a moment: first the one that opens, then the next of the same group
        var groups = Combat.AllOf(vocation).Where(x => !x.Passive && x.Group != 0).DistinctBy(x => x.Id).GroupBy(x => x.Group).ToDictionary(g => g.Key, g => g.OrderBy(x => x.Extra).Select(x => x.Id).ToArray());
        var step = new Dictionary<int, (int Next, long Until)>();
        bool Shows(Combat.Skill x)
        {
            if (!groups.TryGetValue(x.Group, out var row)) return !x.Extra;
            var (now, until) = step.GetValueOrDefault(x.Group);
            return Array.IndexOf(row, x.Id) == (Environment.TickCount64 < until ? now : 0);
        }
        var used = new Dictionary<int, int>();
        long began = Environment.TickCount64, next = 0, since = 0;
        while (Environment.TickCount64 - began < seconds * 1000)
        {
            await Task.Delay(30);
            if (fight.IsUsingForTest(pid)) { if (Environment.TickCount64 - since > 2500) { fight.Release(pid); since = Environment.TickCount64; } continue; } // lets go of what he holds
            if (Environment.TickCount64 < next) continue;
            foreach (var x in skills)
            {
                int id = x.Id;
                if (!Shows(x) || !purse.Affords(perks.Costs(id)) || !fight.LetsForTest(pid, id, foe) || rests.Use(pid, id, perks, perks.HasBar(id)) is not null) continue;
                var body = new byte[49];
                BinaryPrimitives.WriteInt32LittleEndian(body, id);
                BinaryPrimitives.WriteInt64LittleEndian(body.AsSpan(4), foe);
                fight.Cast(pid, at, new(id, foe, body), World.Moment);
                used[id] = used.GetValueOrDefault(id) + 1;
                since = Environment.TickCount64;
                if (groups.TryGetValue(x.Group, out var row) && row.Length > 1) step[x.Group] = ((Array.IndexOf(row, id) + 1) % row.Length, since + 5000);
                next = Environment.TickCount64 + 900; // nobody presses faster
                break;
            }
        }
        double done = post.Practised.TryGetValue(pid, out var hit) ? hit.Damage : 0;
        if (done == 0) Console.WriteLine($"NULL class {vocation} way {mastery}: {string.Join(" | ", fight.MistakesForTest.Take(6))}");
        stop.Cancel();
        await running;
        fight.UsePrograms(false);
        return new(vocation, mastery, gear, talents, patient, stats.Attack, stats.Health, done / seconds, string.Join(" ", used.OrderByDescending(u => u.Value).Take(6).Select(u => $"{u.Key}x{u.Value}")));
    }
}
