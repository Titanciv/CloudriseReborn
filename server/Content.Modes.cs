using System.Text.Json;

namespace CloudriseReborn;

using Table = Dictionary<object, object?>;

/// <summary>
/// The small games, see <see cref="Modes"/>: every search of the client that is for one (arena_queue), and how the figures look that stand on their maps. Where those stand comes from the tables of the
/// original (original.json), without them only the searches are left.
/// </summary>
static partial class Content
{
    static void WriteModes(Source from) => Write(Modes.FileName, Optional<Modes.Book>("The small games", new(), () => ModeContent(from.Tables, from.Original)), true);

    internal static Modes.Book ModeContent(Dictionary<string, Table> t, Origin.File? original)
    {
        const int Battlefield = 1, Game = 4;
        static int[] MapsOf(Table q) => Sub(q, "scene_tid_list") is { Count: > 0 } list ? [.. list.Values.Where(v => v is long or double).Select(v => Convert.ToInt32(v)).Where(m => m > 0).Distinct()] : [Int(q, "scene_tid")];
        var searches = (t.GetValueOrDefault("arena_queue")?.Values.OfType<Table>() ?? []).Where(q => Int(q, "queue_type") is Battlefield or Game).OrderBy(q => Int(q, "id"))
            .Select(q => new Modes.Search(Int(q, "id"), Str(q, "queue_name"), MapsOf(q), Math.Max(1, Int(q, "team_num")), Math.Max(1, Int(q, "team_player_num")), Int(q, "level_limit"))).ToArray();
        var figures = new SortedDictionary<int, Dictionary<string, JsonElement>>();
        foreach (int tid in searches.SelectMany(s => s.Maps).Distinct().Select(m => original?.Maps.GetValueOrDefault(m)).OfType<Origin.Plan>().SelectMany(p => p.Folk.Select(f => f.Tid)).Concat(Play.Figures).Distinct())
            if (Sub(t.GetValueOrDefault("new_npcs") ?? [], (long)tid) is { } row)
            {
                var look = LookOf(row).ToDictionary(f => f.Key, f => JsonSerializer.SerializeToElement(f.Value));
                look["tid"] = JsonSerializer.SerializeToElement(tid);
                figures[tid] = look;
            }
        Program.Log($"Small games: {searches.Length} searches of the client, {figures.Count} figures");
        return new() { Searches = searches, Figures = figures };
    }
}
