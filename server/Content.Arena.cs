namespace CloudriseReborn;

using Table = Dictionary<object, object?>;

/// <summary>The searches for the arena and its ranks, see <see cref="Matches"/>.</summary>
static partial class Content
{
    static void WriteArena(Source from) => Write(Matches.FileName, Optional<Matches.Book>("The arena", new(), () => ArenaContent(from.Tables)), true);

    internal static Matches.Book ArenaContent(Dictionary<string, Table> t)
    {
        // The table has three more of older versions, the window only knows these. For practice it counts both teams as one
        var searches = (t.GetValueOrDefault("arena_queue")?.Values.OfType<Table>() ?? []).Where(q => Int(q, "id") is Matches.Small or Matches.Large or Matches.Practice && Int(q, "team_player_num") > 1).OrderBy(q => Int(q, "id"))
            .Select(q => new Matches.Search(Int(q, "id"), Int(q, "team_player_num") * Int(q, "team_num") / 2, Numbers(q, "member_limit"), Numbers(q, "scene_tid_list"), Int(q, "level_limit"))).ToArray();
        Matches.Step[] Steps(string table) => [.. (t.GetValueOrDefault(table) ?? []).Where(r => r.Key is long && r.Value is Table).OrderBy(r => (long)r.Key).Select(r => (Table)r.Value!).Select(r => new Matches.Step(
            Int(r, "rank_lv"), Int(r, "rank_score"), Int(r, "k"), Int(r, "minus_K"), Int(r, "healer_plus_score"), Int(r, "minus_healer_plus_score"), Int(r, "money_win"), Int(r, "money_limit"),
            Int(r, "is_score_fall") != 0, Int(r, "is_subrank_fall") != 0, Int(r, "is_rank_fall") != 0))];
        var book = new Matches.Book { Searches = searches, Small = Steps("pvprank"), Large = Steps("pvp5v5rank") };
        Program.Log($"Arena: {searches.Length} searches, {book.Small.Length} and {book.Large.Length} steps of the ranks");
        return book;
        static int[] Numbers(Table row, string key) => [.. (Sub(row, key) ?? []).Values.Where(v => v is long or double).Select(v => Convert.ToInt32(v)).Distinct().Order()];
    }
}
