using System.Net;
using System.Net.Sockets;

namespace CloudriseReborn;

/// <summary>Shooting at what the cross of the client points at, in the snowball fight and at the banquet of the pumpkins. Needs the rows of the small games (rows-games.bin) and the tables of the original.</summary>
static partial class SelfTest
{
    static async Task ShotsOverTheWire(string dir, CancellationToken all)
    {
        if (Modes.Of("snow") is not { } snow) { Console.WriteLine("     (no tables of the original: the snowball fight is left out)"); return; }
        using var stop = CancellationTokenSource.CreateLinkedTokenSource(all);
        Directory.CreateDirectory(dir);
        Modes.ForTest = new() { CountdownSeconds = 10, WaitSeconds = 600 };
        Expect(!Modes.IsOpen(snow) && (Modes.ForTest = Modes.ForTest with { OwnGames = true }).OwnGames && Modes.IsOpen(snow), "Snowball fight: an extra, it exists where the host wants it");
        Game.ContestScale = 0.1;
        var accounts = new Accounts(dir);
        var game = new Game(dir, accounts);
        var fight = game.FightForTest;
        if (!fight.HasPrograms) { Console.WriteLine("     (no programs: the snowball fight is left out)"); return; }
        var listener = new TcpListener(IPAddress.Loopback, 0);
        _ = Program.Serve(listener, game, stop.Token);
        _ = game.RunWorld(stop.Token);
        using var a = await Player(game, listener, accounts, "Anna", stop.Token);
        using var b = await Player(game, listener, accounts, "Bert", stop.Token);
        Connection ca() => game.PlayerForTest(a.Pid)!;
        Connection cb() => game.PlayerForTest(b.Pid)!;
        async Task Until(Func<bool> done, string what)
        {
            for (int i = 0; i < 600; i++) { if (done()) return; await Task.Delay(25, all); }
            throw new Exception($"Snowball fight: nothing came while waiting for {what}. {string.Join(" | ", a.LastHeard)} / {string.Join(" | ", b.LastHeard)}");
        }
        await Until(() => game.PlayerForTest(a.Pid) is { InWorld: true } && game.PlayerForTest(b.Pid) is { InWorld: true }, "the first map");
        foreach (var who in new[] { a, b }) { await who.Say(115, 0, "!level 73"); await who.Say(115, 0, "!map 3"); }
        await Until(() => ca() is { InWorld: true, Place.Map: 3 } && cb() is { InWorld: true, Place.Map: 3 }, "Cloudrise");
        Expect(snow is { Most: 5, EachAlone: true, Level: 73, Maps: [2016] } && Modes.Of("snowfield") is { Most: 10, Maps: [2017] }, "Snowball fight: what the client says about both");

        await a.Say(115, 0, "!play snow");
        await Until(() => a.Hears("You are on the list for Driving Snow"), "signed up");
        await b.Say(115, 0, "!play snow now");
        await Until(() => game.ContestForTest(a.Pid) is { Step: Game.ContestStep.Running }, "the fight");
        var m = game.ContestForTest(a.Pid)!;
        await Until(() => a.Sees(World.Look(a.Pid, Resources.Extra, 24L)) && a.Sees(World.Look(b.Pid, 68, false)) && b.Sees(World.Look(a.Pid, 67, false)), "the snowballs");
        Expect(fight.HealthForTest(b.Pid) == 120 && fight.BarForTest(a.Pid) == 115 && !b.Sees(World.Look(a.Pid, Resources.Extra, 24L)), $"Snowball fight: a snowman has 120 health, 24 snowballs and a bar of his own, and no name above him ({fight.HealthForTest(b.Pid)}, {fight.BarForTest(a.Pid)})");

        // Both in the open, eight metres apart
        var spot = Origin.Of(2016)!.Arrive!;
        void Stand() { ca().Place = ca().Place with { X = spot[0], Y = spot[1], Z = spot[2], Face = 0 }; cb().Place = cb().Place with { X = spot[0] + 800, Y = spot[1], Z = spot[2], Face = 180 }; }
        double Left() => Math.Round(fight.LifeOf(b.Pid) * 120);
        long clock = World.Moment - 5000; // the clock of a client need not be that of the server
        async Task Throw(int skill, double x, double y, double z, int shots = 1)
        {
            clock += 300;
            await a.Cast(skill, 0, clock);
            for (int i = 1; i <= shots; i++) await a.Say(291, (clock << 8) + i, clock - 10, spot[0] + x, spot[1] + y, spot[2] + z);
        }
        Stand();
        await Task.Delay(600, all); // nobody can be hurt in the first moment
        b.Forget();
        await Throw(381, 800, 0, 60);
        await Until(() => Left() < 120, "the first hit");
        double first = 120 - Left();
        Expect(first is >= 10 and <= 15, $"Snowball fight: a snowball takes 10 to 15 ({first})");
        await Until(() => b.Got(x => x is [173L, long who, long, long, double, double, double] && who == a.Pid), "that the others see it fly");
        Expect(!a.Got(x => x is [173L, ..]) && b.Got(x => x is [173L, _, long number, long time, ..] && (number & 255) == 1 && Math.Abs((number >> 8) - World.Moment) < 2000 && Math.Abs(time - World.Moment) < 2000), "Snowball fight: everybody else sees it fly by the clock of the server");
        double before = Left();
        await Throw(381, 800, 0, 140);
        await Until(() => Left() < before, "a hit on the head");
        Expect(before - Left() is >= 20 and <= 30, $"Snowball fight: twice as much on the head ({before - Left()})");
        before = Left();
        await Throw(381, 400, 0, 60);      // the cross points at a wall between them
        await Task.Delay(300, all);
        await Throw(381, 800, 300, 60);    // past him
        await Task.Delay(300, all);
        await Throw(381, 800, 0, 400);     // above him
        await Task.Delay(300, all);
        await Throw(381, -800, 0, 60);     // behind her
        await Task.Delay(300, all);
        Expect(Left() == before, $"Snowball fight: a wall stops it, and whoever does not stand in its way is not hit ({before - Left()})");
        await Until(() => a.Sees(World.Look(a.Pid, Resources.Extra, 18L)), "the snowballs that are left");
        await Throw(381, 800, 0, 60, shots: 5);
        await Task.Delay(300, all);
        Expect(before - Left() is >= 10 and <= 15, $"Snowball fight: one skill is one snowball, whatever a client says ({before - Left()})");

        // The large one flies, and falls on the way
        fight.Refresh(b.Pid);
        await Task.Delay(200, all);
        await Throw(382, 800, 0, 60);
        await Until(() => Left() < 120, "the large one");
        Expect(120 - Left() == 80 && a.Got(x => x is [122L, long who, ..] && who == a.Pid), $"Snowball fight: the large one takes 80 ({120 - Left()}), and the one who has thrown it sees it burst");

        // The last one of the bag, and new ones
        for (int i = 0; i < 17; i++) { await Throw(381, -800, 0, 300); await Task.Delay(40, all); }
        await Until(() => a.Sees(World.Look(a.Pid, Resources.Extra, 0L)), "the empty bag");
        a.Forget();
        await Until(() => a.Sees(World.Look(a.Pid, Resources.Extra, 24L)), "new snowballs");
        Expect(true, "Snowball fight: after the last one he makes new ones by himself");

        // Knocked over
        for (int i = 0; i < 12 && fight.DeathOf(b.Pid) is null; i++) { await Throw(381, 800, 0, 60); await Task.Delay(120, all); }
        await Until(() => a.Hears("Anna has knocked over Bert"), "that he is knocked over");
        await Until(() => fight.DeathOf(b.Pid) is null && fight.LifeOf(b.Pid) > 0.99, "that he stands again");
        Expect(m.Of(a.Pid)!.Points == 1 && a.Got(x => x is [490L, _, LuaTable t] && Equals(t[$"RD.WinterPvp.cehua.{a.Pid}.WinterPvp.Player.nPlayerScore"], 1L)) && fight.HealthForTest(b.Pid) == 120 && fight.BarForTest(b.Pid) == 115,
            "Snowball fight: a point for it on the board, and he comes back as a snowman");
        await b.Say(115, 0, "!leave");
        await Until(() => a.Hears("1. Anna: 1 knocked over, 0 times knocked over"), "the end");
        await Until(() => ca() is { InWorld: true, Place: { Map: 3, Copy: null } } && cb() is { InWorld: true, Place: { Map: 3, Copy: null } }, "the way back");
        Expect(fight.HealthForTest(a.Pid) > 1000 && fight.BarForTest(a.Pid) == 0 && fight.BarForTest(b.Pid) == 0, "Snowball fight: with the end everybody is himself again");

        if (Modes.Of("pumpkins") is not { } banquet) { stop.Cancel(); return; }
        Expect(banquet is { Teams: 2, Size: 5, Maps: [2053] }, "Pumpkins: two sides of five");
        a.Forget(); b.Forget();
        await a.Say(115, 0, "!play pumpkins");
        await Until(() => a.Hears("You are on the list for The Pumpkin Banquet"), "signed up");
        await b.Say(115, 0, "!play pumpkins now");
        await Until(() => game.ContestForTest(a.Pid) is { Step: Game.ContestStep.Running }, "the banquet");
        m = game.ContestForTest(a.Pid)!;
        var (hides, seeks) = m.Of(a.Pid)!.Team == 0 ? (a, b) : (b, a);
        Connection ch() => game.PlayerForTest(hides.Pid)!;
        Connection cs() => game.PlayerForTest(seeks.Pid)!;
        await Until(() => hides.Sees(World.Look(hides.Pid, Resources.Extra, 100L)), "that the spirit can fly");
        Expect(fight.HealthForTest(hides.Pid) == 500 && fight.BarForTest(hides.Pid) == 450 && hides.Sees(World.Look(hides.Pid, Resources.MostExtra, 100L)) && seeks.Sees(World.Shape(hides.Pid, "active_pumpkiner", 1320)) && fight.BarForTest(seeks.Pid) == 0,
            $"Pumpkins: a spirit stands 500 and has its own body and bar, the seekers still wait ({fight.HealthForTest(hides.Pid)}, {fight.BarForTest(hides.Pid)}, {fight.BarForTest(seeks.Pid)})");

        // It sees what it can become, and becomes it
        var candle = Origin.Of(2053)!.Folk.First(f => f.Tid == 22582);
        ch().Place = ch().Place with { X = candle.At[0] + 100, Y = candle.At[1], Z = candle.At[2] };
        await Until(() => m.Around(m.Of(hides.Pid)!, 300).Any(t => t.Tid == 22582 && ch().Sees(t.Id)), "the candle");
        long thing = m.Around(m.Of(hides.Pid)!, 300).First(t => t.Tid == 22582).Id;
        await hides.Cast(2632, 0, World.Moment);
        await Until(() => hides.Got(x => x is [567L, long what, ..] && what == thing && x.Contains(4545L)), "the bright edge of the candle");
        Expect(!seeks.Got(x => x is [567L, ..] && x.Contains(4545L)), "Pumpkins: only the spirit sees what it can become");
        await hides.Say(11, thing);
        await Until(() => seeks.Sees(World.Shape(hides.Pid, "active_halloween_candle", 0)) && seeks.Sees(World.Look(hides.Pid, 58, false)) && seeks.Sees(World.Look(hides.Pid, 68, false)) && seeks.Sees(World.Look(hides.Pid, Fight.BodySize, "2.3")), "the candle it has become");
        Expect(true, "Pumpkins: it is a thing among things, as large as those are and without a name above it");

        // The others come in, and one of them throws a pumpkin
        await Until(() => fight.BarForTest(seeks.Pid) == 451 && seeks.Got(x => x is [567L, ..] && x.Contains(4570L)), "the seekers");
        var bucket = Origin.Of(2053)!.Folk.First(f => f.Tid == 22584); // there is room around this one
        var here = ch().Place = ch().Place with { X = bucket.At[0] + 100, Y = bucket.At[1], Z = bucket.At[2] };
        cs().Place = cs().Place with { X = here.X - 600, Y = here.Y, Z = here.Z, Face = 0 };
        seeks.Forget();
        async Task Draw(int skill, double beside)
        {
            clock = World.Moment;
            await seeks.Cast(skill, 0, clock);
            await Task.Delay(300, all);
            await seeks.LetGo();
            await Task.Delay(50, all);
            await seeks.Say(291, (clock << 8) + 1, World.Moment, here.X, here.Y + beside, here.Z + 60);
        }
        double Stands() => Math.Round(fight.LifeOf(hides.Pid) * 500);
        await Draw(2635, 250);
        await Task.Delay(500, all);
        Expect(Stands() == 500, "Pumpkins: an arrow past it does nothing");
        cs().Place = cs().Place with { X = here.X - 2350 }; // it flies in an arc, so far for the short time he has drawn back his arm
        await Draw(2634, 0);
        await Until(() => seeks.Sees(World.Shape(hides.Pid, "active_pumpkiner", 1320)), "that it is found");
        cs().Place = cs().Place with { X = here.X - 600 };
        await Until(() => seeks.Sees(World.Look(hides.Pid, 68, true)), "its name");
        Expect(Stands() is < 500 and > 300, $"Pumpkins: a pumpkin shows whoever hides near it ({Stands()})");
        double left = Stands();
        await Draw(2635, 0);
        await Until(() => Stands() < left, "the first arrow");
        Expect(left - Stands() == 300, $"Pumpkins: an arrow takes 300 ({left - Stands()})");
        await Draw(2635, 0);
        await Until(() => a.Hears("has found"), "the second arrow");
        await Until(() => m.Step == Game.ContestStep.Over, "the end");
        await Until(() => a.Hears("The seekers have found everybody") && a.Hears($"1. {(seeks == a ? "Anna" : "Bert")}: seeker, 60 points"), "the result");
        await Until(() => ca() is { InWorld: true, Place: { Map: 3, Copy: null } } && cb() is { InWorld: true, Place: { Map: 3, Copy: null } }, "the way back");
        Expect(fight.DeathOf(hides.Pid) is null && fight.BarForTest(hides.Pid) == 0 && fight.BarForTest(seeks.Pid) == 0 && fight.HealthForTest(hides.Pid) > 1000, "Pumpkins: nobody falls, and everybody is himself again");

        // Alone there is somebody to throw at, and one gets to see both sides of the banquet
        await Until(() => !fight.IsFighting(a.Pid), "peace");
        Game.ContestScale = 0.03;
        a.Forget();
        await a.Say(115, 0, "!play snow now");
        await Until(() => game.ContestForTest(a.Pid) is { Step: Game.ContestStep.Running } && fight.On(game.ContestForTest(a.Pid)!.Scene).Length == 5, "the practice");
        m = game.ContestForTest(a.Pid)!;
        var target = fight.On(m.Scene)[0];
        Expect(Math.Round(target.MaxHp) == 120 && target.Idle, $"Snowball fight: alone there are snowmen that hold still ({target.MaxHp:0})");
        ca().Place = ca().Place with { X = target.Npc.X - 500, Y = target.Npc.Y, Z = target.Npc.Z };
        await Until(() => a.Sees(World.Look(a.Pid, Resources.Extra, 24L)), "the snowballs");
        clock = World.Moment;
        await a.Cast(381, 0, clock);
        await a.Say(291, (clock << 8) + 1, clock, (double)target.Npc.X, (double)target.Npc.Y, (double)target.Npc.Z + 60);
        await Until(() => target.Hp < 120, "a hit");
        Expect(120 - target.Hp is >= 9.5 and <= 15.5, $"Snowball fight: and they take as much as a player ({120 - target.Hp:0.0})");
        await Until(() => ca() is { InWorld: true, Place: { Map: 3, Copy: null } }, "the way back");
        await Until(() => !fight.IsFighting(a.Pid), "peace");
        await a.Say(115, 0, "!play pumpkins now");
        await Until(() => fight.BarForTest(a.Pid) == 450, "the spirit");
        await Until(() => fight.BarForTest(a.Pid) == 451, "the seeker");
        await Until(() => a.Hears("1. Anna: seeker, "), "the end");
        await Until(() => ca() is { InWorld: true, Place: { Map: 3, Copy: null } }, "the way back");
        Expect(fight.BarForTest(a.Pid) == 0, "Pumpkins: alone one sees both sides");
        stop.Cancel();
    }
}
