using System.Globalization;
using System.Text.Json;
using Table = System.Collections.Generic.Dictionary<object, object?>;

namespace CloudriseReborn;

/// <summary>What lies hidden all over the world, and where.</summary>
static partial class Content
{
    /// <summary>
    /// The client has a table of everything hidden ("treasure"): what it looks like and what it gives, but not where it lies. Players wrote the places down. Here they are by map: the number in
    /// that table, then the place in metres as the map of the client shows it. ^ is on top of a roof, a tree or a rock, ' on top of a table, a cupboard or a stone, + one floor up, ++ two.
    /// Only the numbers were taken over, from a list of 2020 (gbyhn.com.tw), read on 2027-01-01. Where a Chinese wiki names a place as well (wiki.biligame.com/gjqtwiki, twelve of them) the two agree to two metres.
    /// </summary>
    static readonly Dictionary<int, string> HiddenPlaces = new()
    {
        [2] = "12 52 23+, 67 11 -1, 74 90 -173^, 483 2 51",
        [3] = "37 -794 419', 68 -605 463^, 76 -768 709++, 77 -795 670, 101 -848 778', 102 -495 663, 103 -776 496', 416 -770 676', 417 -791 404, 418 -380 662', " +
            "419 -415 518', 420 -794 763', 421 -574 684', 422 -432 424', 423 -568 763', 424 -600 712, 425 -413 614, 426 -622 658, 427 -606 664, 429 -808 730, " +
            "431 -357 582', 433 -655 630, 434 -812 752, 436 -764 441', 438 -770 708', 440 -766 451, 441 -560 524, 442 -423 510, 443 -719 460', 444 -781 405', " +
            "445 -765 590', 446 -692 654', 447 -773 399, 448 -765 481', 449 -443 608++",
        [4] = "71 778 -179', 72 881 -691', 107 792 -462', 259 888 -676', 260 802 -310', 261 854 -208, 264 695 -279, 265 622 -417', 266 633 -408^, 267 852 -448, " +
            "268 883 -661, 270 784 -723, 271 808 -480, 273 764 -613', 274 852 -217, 275 776 -815, 276 879 -226, 277 690 -609', 279 703 -615'",
        [6] = "15 -440 284, 301 -697 -280^, 324 339 -471, 325 87 -434, 326 114 -324^, 327 -341 344, 328 396 -271^, 329 174 444, 330 349 -421', 331 117 -430', " +
            "332 114 -286, 333 28 194, 334 105 396, 335 105 -349, 336 -38 -98^, 337 21 -86, 338 -254 389, 339 -509 238, 340 -380 674+, 341 -164 140', 342 -49 -65+, " +
            "343 -441 -152, 344 -111 239', 345 577 -341, 346 -372 -244^, 347 88 391, 348 -128 350+, 349 -71 338^, 350 -241 113, 351 -537 91, 352 -549 100, " +
            "353 -439 -220, 354 -112 -36, 355 -370 25', 361 -312 379', 362 -321 -77^, 363 -487 -139, 364 67 -330, 365 -715 -166, 366 -349 -356, 367 -362 720, " +
            "373 -375 61, 386 -182 -382",
        [10] = "238 786 323', 239 809 342', 240 810 356, 241 796 343, 242 686 394, 243 -150 -168, 252 786 320",
        [13] = "450 -401 99, 451 -360 -11', 452 -291 -218, 453 -321 -70, 454 -103 -20', 455 -306 -136', 456 -248 241, 457 -235 -107, 458 213 140, 459 -209 -39, " +
            "460 -67 -19, 461 73 85, 464 83 86', 465 -134 241', 466 -196 -65', 467 -201 181', 469 -138 138, 470 -171 123, 471 -394 -5', 472 197 -68, 473 -132 30', " +
            "476 159 -64', 477 -242 119, 479 14 325, 481 -65 68'",
        [14] = "62 26 -69', 64 -308 -310, 100 150 82, 111 -29 114, 148 -14 -33, 149 -46 -62, 152 -268 55', 153 -410 29^, 154 -24 114, 157 29 88', 163 26 -111, " +
            "165 -69 -204, 166 -88 -68, 167 190 -139, 168 -239 -199, 169 55 -92^, 302 -30 -123', 303 -28 -127'",
        [15] = "128 38 130, 129 -35 68, 130 183 581, 131 151 387^, 132 409 -335, 133 230 366+, 134 -80 437', 135 -205 -554', 136 -205 -489, 145 -220 -510, " +
            "155 -229 -507', 158 -263 -473, 159 120 278, 160 -160 445', 161 123 477, 162 154 19^, 170 -106 422, 171 -143 -275, 172 -217 -291, 173 133 -497, " +
            "174 459 -322, 175 258 463+, 176 148 388, 177 116 480', 178 324 405, 179 139 505, 180 179 507', 181 218 365^, 182 -5 -262, 183 446 -339, 184 123 391^, " +
            "185 286 398^, 186 301 367', 187 23 325', 198 174 473, 199 160 328, 200 -679 364, 201 140 626', 202 122 504', 203 145 -514^",
        [16] = "24 -315 -130, 33 -75 279, 70 36 110^, 104 -323 -131', 105 88 235', 106 640 530, 370 -13 -190, 371 -225 90, 379 -415 246, 380 97 -438, 381 -178 51, " +
            "382 -136 72, 383 -377 707, 384 -140 340', 387 -381 143', 388 -114 -424, 389 -368 181, 390 -132 -549, 391 -183 632, 392 -183 -191, 393 111 -157^, " +
            "394 -171 31, 395 -153 -645^, 396 -174 338^, 397 -411 301^, 398 61 -312', 399 128 108, 400 -169 74', 401 -187 82', 402 -195 72, 403 -176 -184', " +
            "404 -111 -404^, 405 -134 355, 406 -193 179', 407 87 178, 408 -196 -670'",
        [17] = "69 243 356, 78 220 325, 79 -164 366, 80 -382 -30, 81 -493 -161, 82 -175 -490^, 83 -355 463', 84 -53 100+, 85 -339 493, 86 -249 529^, 87 -332 480', " +
            "88 132 63', 89 115 103, 91 -111 558, 92 -10 69', 93 -380 495, 94 -500 -521, 95 -493 -363, 96 -507 -517, 97 269 -330, 98 -247 528, 99 -99 322', " +
            "137 -358 519, 138 132 66', 139 -105 -32, 140 -166 -319', 141 -229 -291, 142 -12 -61, 143 -59 169, 144 -532 -506', 146 -531 -110, 188 107 365, " +
            "189 168 216, 190 260 333, 191 -38 -520^, 192 -154 404, 193 -90 -445, 194 -247 527, 195 -275 -447, 196 -346 484, 197 -458 -99^, 368 -366 -307^, " +
            "369 171 53, 372 -144 -378, 410 -71 195",
        [19] = "208 -344 14, 209 -254 -195, 210 -1 -166^, 211 -341 -114^, 212 -144 121', 213 -52 -81, 214 -175 -81, 215 -190 -145, 216 2 -405, 217 120 -492, " +
            "218 89 -465^, 219 180 -530, 220 -57 -2, 221 -159 5, 222 -87 48, 223 -38 -62', 224 -318 8^, 225 -307 108, 226 -217 -257, 227 -272 -174, 228 -144 -151, " +
            "229 -219 -182^, 230 -144 -244",
        [21] = "204 5 170, 205 108 -152'",
        [22] = "253 -92 -435, 254 -153 -359, 289 -387 162, 290 -534 130, 291 -290 335",
        [23] = "255 22 -216, 256 -145 -184",
        [25] = "244 -24 -748, 245 -25 -633', 246 66 -607, 247 39 -969, 248 184 -953, 249 148 -1196', 250 38 -1063', 251 27 -1236'",
        [99] = "462 188 -31, 463 166 -27', 468 160 -64', 474 74 188, 475 47 78, 478 110 232, 480 219 -113, 482 -27 37'",
        [2521] = "40 -157 -177, 41 13 20^, 42 -11 18^, 43 -98 195', 44 64 18, 45 -3 18, 46 55 -30^, 47 139 -89, 48 74 -81, 49 7 -135, 50 -168 154', 51 -167 73', " +
            "54 135 -87, 55 -196 -148, 75 -148 18^, 385 23 26'",
        [2526] = "374 -371 675, 532 53 -323, 533 -5 -446, 534 8 -282', 535 -4 -268, 536 -186 -52, 537 -264 -261, 538 -422 -153, 539 -254 -159, 540 -434 -178', " +
            "541 -449 -63, 542 -417 -320', 543 -306 559', 544 -247 -367, 545 -126 -100, 546 -651 -321', 547 -259 -265, 548 -583 -408, 549 -269 -387, 550 -183 3, " +
            "551 -356 681, 552 -320 592, 553 -88 -255, 554 -241 606",
        [3000] = "26 139 11', 39 86 -20, 57 -17 240, 58 216 186, 60 138 -13, 63 -30 28",
        [3001] = "59 88 -68^, 114 -17 16",
        [3002] = "65 -13 37",
        [3003] = "66 -56 -26",
        [3004] = "13 -62 -139, 484 -31 -126",
        [3005] = "14 591 -237",
        [3006] = "257 -32 405, 280 122 -133', 281 0 -141, 282 41 -94', 284 -72 -275, 285 89 -152', 286 5 -119, 288 -189 374', 485 -165 283, 486 -20 285, 487 -66 409', " +
            "488 -176 374^",
    };

    /// <summary>A box the client's compass points at, for what has no figure of its own.</summary>
    const int HiddenBox = 2520;
    /// <summary>From here on the closest ground one can walk to says little about the height of a place, and from there on nothing at all.</summary>
    const double FarOff = 1_500, TooFar = 30_000;
    const double WithinSight = 6_000, Storeys = 300;

    static IEnumerable<(int Id, int Map, double X, double Y, string Height)> Hiding()
    {
        foreach (var (map, all) in HiddenPlaces)
            foreach (var one in all.Split(", "))
            {
                var part = one.TrimEnd('^', '\'', '+').Split(' ');
                yield return (int.Parse(part[0], CultureInfo.InvariantCulture), map, 100.0 * int.Parse(part[1], CultureInfo.InvariantCulture), 100.0 * int.Parse(part[2], CultureInfo.InvariantCulture), one[one.TrimEnd('^', '\'', '+').Length..]);
            }
    }

    /// <summary>
    /// Everything hidden that has a place, as the server needs it. The height is that of the closest ground one can walk to. With the client's exact heights the thing lies right at its place,
    /// on the floor its note speaks of.
    /// </summary>
    static SortedDictionary<int, Collectibles.Find> HiddenThings(Source from, IReadOnlyDictionary<int, Collectibles.Entry> collections)
    {
        var t = from.Tables;
        var table = Sub(t.GetValueOrDefault("treasure"), "tRows") ?? t.GetValueOrDefault("treasure") ?? [];
        var hidden = new SortedDictionary<int, Collectibles.Find>();
        var (far, boxes, moved) = (new List<string>(), 0, 0);
        foreach (var here in Hiding().GroupBy(h => h.Map))
        {
            if (!from.Maps.ContainsKey(here.Key)) { Program.Log($"Hidden things: map {here.Key} is not in the client"); continue; }
            var stations = from.Stations.Values.Where(s => s.Map == here.Key).Select(s => (float[])[(float)s.X, (float)s.Y, (float)s.Z]).ToArray();
            float[][] ground = [.. GroundAround(from, here.Key, stations)];
            if (ground.Length == 0) ground = stations;
            float[][] folk = [.. from.Folk.GetValueOrDefault(here.Key, []), .. stations];
            var heights = from.HeightsOf(here.Key);
            foreach (var (id, map, x, y, height) in here)
            {
                if (Sub(table, (long)id) is not { } row) { Program.Log($"Hidden thing {id} is not in the client"); continue; }
                double Away(float[] p) => Math.Sqrt((p[0] - x) * (p[0] - x) + (p[1] - y) * (p[1] - y));
                if (ground.MinBy(Away) is not { } at) { Program.Log($"Hidden thing {id}: no ground on map {map}"); continue; }
                double off = Away(at);
                // Where one floor lies above another, the one is meant on which somebody stands nearby
                if (folk.Where(p => Away(p) < WithinSight).MinBy(Away) is { } somebody && ground.Where(p => Away(p) <= off + Storeys).MinBy(p => Math.Abs(p[2] - somebody[2])) is { } other
                    && Math.Abs(other[2] - at[2]) > Storeys) at = other;
                if (off > FarOff) far.Add($"{id} on map {map} by {off / 100:0} m");
                float[]? perch = null;
                try { if (heights is not null) perch = PerchOf(heights, x, y, at[2], height, off > FarOff); }
                catch (InvalidDataException e) { Program.Log($"Hidden thing {id}: the heights of map {map} cannot be read, {e.Message}"); }
                if (perch is not null) (at, moved) = (perch, moved + 1);
                else if (off > TooFar) continue; // anywhere else would only mislead

                int tid = Int(row, "npc_id"), collection = 0, feeds = 0;
                if (Str(row, "reward_collection").Split('#') is [var gives, ..] parts && int.TryParse(gives, out int book) && collections.ContainsKey(book))
                    (collection, feeds) = (book, parts.Length > 1 && int.TryParse(parts[1], out int more) ? more : 0);
                var figure = Sub(t["new_npcs"], (long)tid);
                if (figure is null) (figure, tid, boxes) = (Sub(t["new_npcs"], (long)HiddenBox) ?? [], HiddenBox, boxes + 1);
                var items = (Sub(row, "item_reward")?.Values.OfType<Table>() ?? []).Select(i => (int[])[Int(i, "tbl_id") << 24 | Int(i, "pid"), Int(i, "count"), i.GetValueOrDefault("bBind") is true ? 1 : 0]).Where(i => i[0] > 0 && i[1] > 0).ToArray();
                hidden[id] = new(map, [at[0], at[1], at[2]], tid, NpcFields.Where(figure.ContainsKey).ToDictionary(f => f, f => JsonSerializer.SerializeToElement(figure[f])), Unwrapped(Str(row, "name")),
                    collection, feeds, Int(row, "reward_gold"), items, Math.Clamp(Int(row, "sing_time"), 0, 10_000), row.GetValueOrDefault("is_show_in_map") is true);
            }
        }
        Program.Log($"{hidden.Count} things lie hidden on {HiddenPlaces.Count} maps, {moved} of them right at their place{(boxes > 0 ? $", {boxes} look like a box" : "")}. Far from any ground one can walk to: {(far.Count == 0 ? "none" : string.Join(", ", far))}");
        return hidden;
    }

    /// <summary>Where something lies exactly, null if the heights of the map do not say it. Ground: the height of the closest ground one can walk to. Lost: that is far off and says little.</summary>
    static float[]? PerchOf(HeightMap heights, double x, double y, double ground, string height, bool lost)
    {
        const double Storey = 250, Above = 300, Near = 250, Highest = 2500;
        // The places are whole metres, so what is beside the point counts as well
        var spots = new[] { (0, 0), (50, 0), (-50, 0), (0, 50), (0, -50), (50, 50), (-50, -50), (50, -50), (-50, 50), (100, 0), (-100, 0), (0, 100), (0, -100) }
            .SelectMany(o => heights.Floors(x + o.Item1, y + o.Item2).Select(z => (X: x + o.Item1, Y: y + o.Item2, Z: (double)z, Off: Math.Abs(o.Item1) + Math.Abs(o.Item2)))).ToArray();
        if (spots.Length == 0) return null;
        if (lost) ground = spots.MinBy(s => (s.Off, Math.Abs(s.Z - ground))).Z;
        (double X, double Y, double Z, int Off)? best = height switch
        {
            "^" => spots.Where(s => s.Z >= ground - Near && s.Z <= ground + Highest).OrderByDescending(s => s.Z).ThenBy(s => s.Off).Cast<(double, double, double, int)?>().FirstOrDefault(),
            "'" => spots.Where(s => s.Z >= ground - Near && s.Z <= ground + Above).OrderByDescending(s => s.Z).ThenBy(s => s.Off).Cast<(double, double, double, int)?>().FirstOrDefault(),
            "+" or "++" => Up(height.Length),
            _ => null,
        };
        best ??= spots.Where(s => Math.Abs(s.Z - ground) <= Near).OrderBy(s => s.Off).ThenBy(s => Math.Abs(s.Z - ground)).Cast<(double, double, double, int)?>().FirstOrDefault();
        return best is var (px, py, pz, _) ? [(float)px, (float)py, (float)pz] : null;

        // The lowest floor is the ground of the house, each of the others is at least a storey above the one before
        (double, double, double, int)? Up(int storeys)
        {
            var floors = spots.Where(s => s.Off == 0).Select(s => s.Z).Order().ToArray();
            if (floors.Length == 0) return null;
            double at = floors[0];
            for (int i = 0; i < storeys; i++)
            {
                double next = floors.FirstOrDefault(f => f >= at + Storey, double.NaN);
                if (double.IsNaN(next)) return null;
                at = next;
            }
            return (x, y, at, 0);
        }
    }
}
