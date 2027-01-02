namespace CloudriseReborn;

/// <summary>
/// Maps of a later version (see <see cref="ClientCopy"/>): only somebody whose game has them can go there, any other client would show the picture of the loading for ever. So the server asks each client which ones
/// it has, and nobody goes to a map his game does not have: not by himself, not with his group and not when somebody calls him.
/// </summary>
sealed partial class Game
{
    const string LaterMapsScript = "scripts/cloudrise/later_maps.lua";
    /// <summary>For the self-test: accounts whose players count as having all maps. They have no files at all.</summary>
    internal static Predicate<string>? HasAllMaps;

    /// <summary>
    /// The client runs a text that its server sends with a call of one of its own functions (714, SYSTEM.DoClientEnvScript). This one looks for a file of each map and answers as a button of a window does. The
    /// question comes with the list of characters and once more in the world, whichever the client hears first.
    /// </summary>
    static async Task AskForLaterMaps(Connection c, CancellationToken stop)
    {
        if (Travel.Later.Count == 0 || c.LaterMaps is not null || c.AskedForMaps++ >= 2) return;
        string files = string.Join(", ", Travel.Later.Select(m => $"[{m.Key}] = \"{m.Value}\""));
        await c.Send(stop, World.InvokeClient, "SYSTEM", "DoClientEnvScript", $$"""
            local has = {}
            for map, file in pairs({ {{files}} }) do
                local fine, found = pcall(function() return __script_system_root_vfs:stat(file) end)
                if fine and found then has[#has + 1] = map end
            end
            SYSTEM.RemoteInvokeToServer("{{LaterMapsScript}}", "Has", has)
            """, "later_maps");
    }

    /// <summary>The answer. What is not one of these maps does not matter.</summary>
    static bool HasLaterMaps(Connection c, object?[] values)
    {
        if (values is not [LuaTable has, ..]) return false;
        bool first = c.LaterMaps is null;
        c.LaterMaps = [.. has.Array.OfType<long>().Where(m => Travel.Later.ContainsKey((int)m)).Select(m => (int)m)];
        if (first) c.Log($"Has {c.LaterMaps.Count} of {Travel.Later.Count} later maps");
        return true;
    }

    /// <summary>Somebody who was on such a map the last time and now plays with a game that does not have it begins in Cloudrise.</summary>
    static Place WhereItCanBe(Connection c, Place at) => CanShow(c, at.Map) ? at : Travel.Command($"!map {Cloudrise}", 0) ?? Travel.BirthOf(0);
    const int Cloudrise = 14;

    /// <summary>Whether the client of this player can show a map.</summary>
    static bool CanShow(Connection c, int map) => !Travel.Later.ContainsKey(map) || c.LaterMaps?.Contains(map) == true || HasAllMaps?.Invoke(c.Account) == true;
}
