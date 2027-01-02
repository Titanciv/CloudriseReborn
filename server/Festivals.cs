using System.Globalization;

namespace CloudriseReborn;

/// <summary>
/// When the festivals of a year are. The calendar of the original names their days for years to come (event_info of its tables, up to 2033), every day begins at six. Without those tables nobody knows more than
/// <see cref="Decorations"/> does.
/// </summary>
static class Festivals
{
    /// <summary>Those that come back every year, by their key in the calendar. The names are those of the western client, or our own translation where it has none (marked with a star in the docs).</summary>
    public static readonly (string Key, string Name)[] Known =
    [
        (NewYear, "Spring Festival"), ("2020Lanternfestival", "Lantern Festival"), ("makeup", "Bu Chun Yerong"), (Kites, "Spring Outing"), ("51paizhao", "Summer Outing"), ("2021Childrensday", "Children's Day"),
        ("rowing", "Dragonboat Race"), ("beach_activity", "Summer Event"), (Magpies, "Magpie Festival"), ("2020Midautum", "Mid-Autumn Festival"), (Dragonstar, "Dragonstar Festival"), ("2021Halloween", "Great Golden Pumpkins Banquet"),
        ("doubleEleven", "Dissolution of the Curse of the Lone Phoenix"), ("2021Winter", "Winter Solstice"),
    ];
    public const string NewYear = "chinesenewyear", Kites = "qingming", Magpies = "2021qixi", Dragonstar = "shopanniversary";

    static readonly TimeSpan Morning = TimeSpan.FromHours(6);
    static DateTime? Day(string text) => DateTime.TryParseExact(text, ["yyyy-M-d", "yyyy-MM-dd"], CultureInfo.InvariantCulture, DateTimeStyles.None, out var day) ? day : null;

    /// <summary>The time of a festival that is now, or the next one. Null if the calendar has none.</summary>
    public static (DateTime From, DateTime Until)? Next(string key, DateTime now)
    {
        foreach (var days in Origin.CalendarOf(key))
            if (days is [var first, var last] && Day(first) is { } from && Day(last) is { } until && until + Morning > now) return (from + Morning, until + Morning);
        return null;
    }

    /// <summary>Null: the calendar does not know it.</summary>
    public static bool? IsOn(string key, DateTime now) => Next(key, now) is var (from, _) ? now >= from : Origin.CalendarOf(key).Length > 0 ? false : null;

    /// <summary>Whether it is between two moments the tables write as "chinesenewyear_start+1-06:00:00". Neither of them is a year, so both belong to the festival that is now.</summary>
    public static bool IsBetween(string since, string until, DateTime now)
    {
        DateTime? At(string moment)
        {
            if (KeyOf(moment) is not { } key || Next(key, now - TimeSpan.FromDays(60)) is not var (from, to)) return null;
            string rest = moment[(key.Length + 1)..];
            var day = rest.StartsWith("start", StringComparison.Ordinal) ? from : to;
            rest = rest[(rest.StartsWith("start", StringComparison.Ordinal) ? 5 : 3)..];
            int dash = rest.IndexOf('-');
            if (dash < 0 || !TimeSpan.TryParse(rest[(dash + 1)..], CultureInfo.InvariantCulture, out var hour)) return null;
            return day.Date + TimeSpan.FromDays(int.TryParse(rest[..dash], out int more) ? more : 0) + hour;
        }
        return At(since) is { } begins && At(until) is { } ends && now >= begins && now < ends;
    }

    /// <summary>"chinesenewyear_start-06:00:00" belongs to "chinesenewyear". Null if it is no such moment.</summary>
    public static string? KeyOf(string moment) => new[] { "_start", "_end" }.Select(w => moment.IndexOf(w, StringComparison.Ordinal)).Where(i => i > 0).Select(i => moment[..i]).FirstOrDefault();

    /// <summary>What is on and what comes next, for the chat.</summary>
    public static IEnumerable<string> Told(DateTime now)
    {
        static string Write(DateTime day) => day.ToString("d MMMM", CultureInfo.InvariantCulture);
        var all = Known.Select(f => (f.Name, Time: Next(f.Key, now))).Where(f => f.Time is not null).Select(f => (f.Name, f.Time!.Value.From, f.Time.Value.Until)).ToArray();
        if (all.Length == 0) { yield return "Nobody knows the calendar here. It comes with the tables of the original server"; yield break; }
        foreach (var (name, _, until) in all.Where(f => f.From <= now).OrderBy(f => f.Until)) yield return $"{name}: until {Write(until)}";
        foreach (var (name, from, until) in all.Where(f => f.From > now).OrderBy(f => f.From).Take(3)) yield return $"{name}: {Write(from)} to {Write(until)}";
    }
}
