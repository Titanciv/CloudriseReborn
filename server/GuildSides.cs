using System.Text.Json;

namespace CloudriseReborn;

/// <summary>
/// Which guild fights for which side (see <see cref="Sides"/>), in data/guild-sides.json. It has a file of its own and no column of the database, because other versions of this server
/// read the same database and a step of ours in it would part them. The name belongs to it: a new guild with an old number does not take over what it never chose.
/// </summary>
static class GuildSides
{
    /// <summary>Joined and Left: when the guild last chose a side, and when it last gave one up.</summary>
    public sealed record Choice(string Name, int Side = Sides.None, DateTime? Joined = null, DateTime? Left = null);

    static readonly JsonSerializerOptions Lines = new() { WriteIndented = true, PropertyNamingPolicy = JsonNamingPolicy.CamelCase, PropertyNameCaseInsensitive = true };
    static readonly Lock Gate = new();
    static string? _file;
    static Dictionary<long, Choice> _all = [];

    public static void Open(string dataDir)
    {
        lock (Gate)
        {
            (_file, _all) = (Path.Combine(dataDir, "guild-sides.json"), []);
            if (!File.Exists(_file)) return;
            try
            {
                var read = JsonSerializer.Deserialize<Dictionary<long, Choice>>(File.ReadAllBytes(_file), Lines) ?? [];
                _all = read.Where(g => g.Value is { Name: not null, Side: >= Sides.None and <= Sides.Blue }).ToDictionary();
            }
            catch (Exception e) when (e is JsonException or IOException or UnauthorizedAccessException) { Program.Log($"guild-sides.json is not used: {e.Message}"); }
        }
    }

    public static Choice Of(long guild, string name)
    {
        lock (Gate) return _all.GetValueOrDefault(guild) is { } kept && kept.Name.Equals(name, StringComparison.OrdinalIgnoreCase) ? kept : new(name);
    }

    /// <summary>From now on, and after the next start as well. Null forgets the guild.</summary>
    public static void Keep(long guild, Choice? choice)
    {
        lock (Gate)
        {
            if (choice is null ? !_all.Remove(guild) : (_all[guild] = choice) is null) return;
            if (_file is null) return;
            try { SafeFile.Write(_file, JsonSerializer.SerializeToUtf8Bytes(new SortedDictionary<long, Choice>(_all), Lines)); }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { Program.Log($"guild-sides.json could not be saved: {e.Message}"); }
        }
    }
}
