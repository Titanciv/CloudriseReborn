using System.Globalization;

namespace CloudriseReborn;

/// <summary>
/// What hangs in the towns only at a festival. The client keeps the decorations of all festivals in its maps, each with a name (hide="..." in elems.xml of the map), and shows every one of them at once until the server
/// says which are away: two kinds of lanterns on the same 95 poles of Cloudrise, kites, the stage of an anniversary. When each was there comes from the calendar of the original (date.tab). What belongs to a ceremony
/// that took place once, or to nothing that is known, stays away.
/// </summary>
static class Decorations
{
    /// <summary>A festival: its days as month and day, the same every year, or around the Chinese new year.</summary>
    /// <param name="Key">Its name in the calendar of the original, which knows its days exactly. The others count without that.</param>
    sealed record Time(int From, int To, bool Lunar = false, string Key = "")
    {
        public bool Is(DateTime day)
        {
            if (Key != "" && Festivals.IsOn(Key, day) is { } on) return on;
            if (!Lunar) return day.Month * 100 + day.Day is var n && n >= From && n <= To;
            foreach (int year in new[] { day.Year - 1, day.Year, day.Year + 1 })
                if (NewYear(year) is { } first && (day.Date - first).TotalDays is var off && off >= From && off <= To) return true;
            return false;
        }
        static DateTime? NewYear(int year) { try { return new ChineseLunisolarCalendar().ToDateTime(year, 1, 1, 0, 0, 0, 0); } catch (ArgumentOutOfRangeException) { return null; } }
    }

    static readonly Dictionary<string, Time?> Kinds = new()
    {
        ["xnewyear"] = new(-10, 16, true, Festivals.NewYear), ["newyear"] = new(-10, 16, true, Festivals.NewYear), // the spring festival until the day of the lanterns
        ["kite"] = new(407, 428, false, Festivals.Kites), ["bugmen"] = new(718, 801), ["tongxinjie"] = new(728, 811, false, Festivals.Magpies), ["dianqing"] = new(1006, 1020, false, Festivals.Dragonstar),
        ["fuxi"] = null, ["nvwa"] = null, ["zuoqi"] = null,
        ["laolingguan"] = null, // how the hall looked before, for a memory. The programs of the client show it then
    };
    static readonly Dictionary<int, string[]> Maps = new()
    {
        [14] = ["xnewyear", "kite", "bugmen", "tongxinjie", "zuoqi", "dianqing", "fuxi", "nvwa", "laolingguan"], [3] = ["dianqing"], [4] = ["dianqing", "newyear"],
    };

    /// <summary>What of it is there on a map today, by name. Null if the map has nothing of the kind.</summary>
    public static LuaTable? On(int map, DateTime day)
    {
        if (!Maps.TryGetValue(map, out var names)) return null;
        var t = new LuaTable();
        foreach (var name in names) t.Set(name, Kinds[name]?.Is(day) == true);
        return t;
    }
}
