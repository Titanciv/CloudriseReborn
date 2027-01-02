namespace CloudriseReborn;

/// <summary>The days of the festivals, see <see cref="Festivals"/>.</summary>
static partial class Content
{
    internal static SortedDictionary<string, string[][]> CalendarContent(Original tables)
    {
        var wanted = Festivals.Known.Select(f => f.Key).ToHashSet();
        return new(tables.Rows("date/event_info.tab").Where(r => wanted.Contains(r.Own("event_key")) && r.Own("start_date") != "" && r.Own("end_date") != "")
            .GroupBy(r => r.Own("event_key"), StringComparer.Ordinal).ToDictionary(g => g.Key, g => g.Select(r => new[] { r.Own("start_date"), r.Own("end_date") }).OrderBy(d => DateTime.TryParse(d[0], System.Globalization.CultureInfo.InvariantCulture, out var day) ? day : DateTime.MaxValue).ToArray(), StringComparer.Ordinal), StringComparer.Ordinal);
    }
}
