using System.Buffers.Binary;

namespace CloudriseReborn;

static partial class SelfTest
{
    /// <summary>Floors and walls the server switches: what the client is told, what one player alone gets, what a boss leaves behind, and how the heights tell a bridge from a wall.</summary>
    static void FootingRules()
    {
        byte[] told = World.Footing([107, 1024, 0, 5000]);
        static bool Has(byte[] frame, int number) => (frame[2 + (number - 1) / 8] >> (number - 1 & 7) & 1) != 0;
        Expect(told.Length == 130 && told[0] == 0 && told[1] == 128 && Has(told, 1) && Has(told, 2) && Has(told, 107) && Has(told, 1024) && Enumerable.Range(1, 1024).Count(n => Has(told, n)) == 4, "Floors: the client gets a bit for each number, ground and water are always there");

        const int Map = 1009, Other = 2;
        var copy = new Instance(791, Map, 2, "test", new(5, 0, 0, 0, 0));
        var places = new Dictionary<long, Place> { [1] = new(Map, 0, 0, 0, 0) { Copy = copy }, [Other] = new(Map, 10, 0, 0, 0) { Copy = copy } };
        var frames = new List<(long Pid, int Type, byte[] Frame)>();
        var fight = new Fight((_, _, _, _) => { }, (_, _, _) => { }, (_, _) => { }, places.GetValueOrDefault, (_, _, _) => { }, _ => new Stats(1, Levels.Last, []), _ => null,
            (pid, type, frame) => { lock (frames) frames.Add((pid, type, frame)); }, (_, _, _) => { }, _ => [1, Other]);
        byte[]? Last(long pid) { lock (frames) return frames.LastOrDefault(f => f.Pid == pid && f.Type == World.AllFloors).Frame; }
        var before = Footing.At(Map);
        int scene = places[1].Scene, free = Enumerable.Range(300, 100).First(n => !before.Contains(n));
        fight.Ground(1, arriving: true);
        fight.Ground(Other, arriving: true);
        Expect(Last(1) is { } first && Footing.At(Map).All(n => Has(first, n)) && !Has(first, free), "Floors: whoever arrives hears what is firm on this map");
        fight.SetFloor(Map, scene, free, true);
        Expect(Has(Last(1)!, free) && Has(Last(Other)!, free), "Floors: a bridge appears for everybody");
        fight.SetFloorFor(1, free, false);
        Expect(!Has(Last(1)!, free) && Has(Last(Other)!, free) && !fight.FirmFor(1).Contains(free), "Floors: one player alone loses the ground under his feet");
        fight.SetFloorFor(1, free, true);
        fight.SetFloorFor(Other, free + 1, true);
        Expect(Has(Last(1)!, free) && !Has(Last(1)!, free + 1) && Has(Last(Other)!, free + 1), "Floors: he gets it back, and the wall of a game is only there for whoever plays it");
        int count; lock (frames) count = frames.Count;
        fight.SetFloor(Map, scene, 1, false);
        fight.SetFloor(Map, scene, 2000, true);
        fight.SetFloor(Map, scene, free, true);
        lock (frames) Expect(frames.Count == count, "Floors: nobody takes the ground away, and nothing is said twice");

        // A boss changes the floor and goes home, then again and falls
        var boss = fight.Add(new(1390, 895_071, 0, 0, 0, 0, []) { Boss = true, Size = 1000, Mode = 2 }, Map, scene);
        fight.Provoke(boss, 1);
        fight.SetFloor(Map, scene, free + 2, true);
        fight.SetFloor(Map, scene, free, false);
        bool during = Has(Last(1)!, free + 2) && !Has(Last(1)!, free);
        fight.CalmForTest(boss);
        Expect(during && !Has(Last(1)!, free + 2) && Has(Last(1)!, free), "Floors: when the boss goes home his map is as it was before the fight");

        if (Origin.Of(Map)?.Pieces.FirstOrDefault(p => Footing.DoorTo(p.Name) == 3) is { Number: > 0 } door)
        {
            bool shut = Has(Last(1)!, door.Number), opened = fight.OpenDoor(Map, scene, door.Name);
            Expect(shut && opened && !Has(Last(1)!, door.Number) && !fight.OpenDoor(Map, scene, door.Name), "Floors: the door to the third boss opens once and for good");
        }
        Expect(Footing.DoorTo("door_boss_3") == 3 && Footing.DoorTo("door_boss_x") == 0 && Footing.DoorTo("mask_1_1") == 0, "Floors: the name of a door says which boss it leads to");

        // One tile of heights: on its left half a bridge with the number 107 over nothing, on the right one a wall with the number 50 on the ground
        byte[] info = new byte[41], block = HeightsForTest();
        info[0] = 2;
        foreach (int at in new[] { 1, 5, 25, 29, 33, 37 }) BinaryPrimitives.WriteInt32LittleEndian(info.AsSpan(at), 1);
        var numbers = new SortedDictionary<int, HeightMap.Tally>();
        var heights = new HeightMap(info, name => name == "0_0.block" ? block : null) { Numbers = numbers };
        bool read = heights.Floors(10, 10).SequenceEqual([600]) && heights.Floors(390, 10).SequenceEqual([0, 500]);
        Expect(read && numbers.Keys.SequenceEqual([50, 107]), "Heights: the numbers of the floors are found beside the heights themselves");
        Footing.Span Of(int n) => new(numbers[n].Box, numbers[n].Tiles.Count, (double)numbers[n].Thin / numbers[n].All, (double)numbers[n].Free / numbers[n].All);
        Expect(Of(107) is { Carries: true, Tiles: 1 } bridge && bridge.Box is [0, 0, 580, 400, 400, 600] && !Of(50).Carries, "Heights: a thin floor over nothing carries somebody, a wall on the ground does not");

        static byte[] HeightsForTest()
        {
            var b = new List<byte>();
            void U16(int v) => b.AddRange(BitConverter.GetBytes((ushort)v));
            void I32(int v) => b.AddRange(BitConverter.GetBytes(v));
            void Floor(int mask, int top, int bottom) { b.Add((byte)mask); U16(top / 10); U16(bottom / 10); b.Add(0); b.Add(0); }
            U16(1); U16(1); I32(0); I32(3 * 256); I32(3 * 16);
            for (int cell = 0; cell < 256; cell++) b.AddRange([(byte)((cell & 15) < 8 ? 0 : 1), 0, 0]);
            foreach (int[] mark in new[] { new[] { 1, 2 }, [1, 107], [1, 50] }) for (int i = 0; i < 8; i++) U16(i < mark.Length ? mark[i] : 0);
            I32((2 + 3) * 8); b.Add(2); I32(0); U16(0); U16(2); // the size in memory, two leaves, the picture, where the floors of each leaf begin in steps of 8 bytes
            b.Add(1); U16(1); Floor(2, 600, 580);
            b.Add(2); U16(2); Floor(1, 0, -20); Floor(2, 500, 0);
            U16(0x3C8B);
            return [.. b];
        }
    }
}
