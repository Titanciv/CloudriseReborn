namespace CloudriseReborn;

/// <summary>
/// The side a guild fights for. The client has the window for it (addons/Guild/GuildCampChange), shows the side in all lists and knows the rules: only the leader chooses, and nobody in the
/// guild may belong to the other side. Its text says that a guild has to wait before it can do the same again. No button of this version opens the window, so the server does it (!guild side).
/// </summary>
sealed partial class Guilds
{
    /// <summary>Client: the leader has confirmed. Server: the guild has another side now.</summary>
    public const int WishSide = 443, SideChosen = 135;
    const long OthersInside = 7945692411075597470;

    static int SideOf(Guild g) => GuildSides.Of(g.Id, g.Name).Side;
    static int SideOf(Connection c) => Sides.Of(c.Selected?[IStorage.PreferenceKey] as LuaTable).Side;
    int SideOf(Person p) => playing(p.Pid) is { } o ? SideOf(o) : p.Side;

    /// <summary>The side of the guild somebody is in.</summary>
    public int SideFor(long pid) { lock (_lock) return GuildOf(pid) is { } g ? SideOf(g) : Sides.None; }

    /// <summary>Whether somebody belongs to the other side and so cannot come into this guild. The client leaves such guilds out where it recommends one.</summary>
    public bool IsOfOtherSide(Connection c, long guild) { lock (_lock) return Load(guild) is { } g && Sides.Apart(SideOf(g), SideOf(c)); }

    /// <summary>The leader chooses a side for the guild or gives it up (0). Answers with a text of ours, null if the client has one or it is done.</summary>
    public string? ChooseSide(Connection c, int side, bool atOnce = false)
    {
        lock (_lock)
        {
            if (!Sides.Rules.Enabled) return "The host of this server has switched the two sides off.";
            if (side is < Sides.None or > Sides.Blue || Led(c) is not { } g) return null;
            var was = GuildSides.Of(g.Id, g.Name);
            if (was.Side == side) { Say(c, NoRight); return null; } // the client says the same then
            if (side != Sides.None && store.People(g.Members.Select(m => m.Pid)).Values.Any(p => Sides.Apart(SideOf(p), side))) { Say(c, OthersInside); return null; }
            var now = DateTime.UtcNow;
            if (!atOnce && (side == Sides.None ? was.Left : was.Joined) is { } last && last.AddDays(Sides.Rules.GuildDays) is var free && now < free)
                return $"Your guild can do that again in {Math.Ceiling((free - now).TotalDays)} days.";
            GuildSides.Keep(g.Id, side == Sides.None ? was with { Side = side, Left = now } : was with { Side = side, Joined = now });
            TellAll(g, 0, SideChosen, g.Id, side);
            Program.Log($"Guild {g.Id} fights for {Sides.Plain(side)} now");
            return null;
        }
    }

    /// <summary>A member has chosen a side or left it. The others see that in their list.</summary>
    public void SideOfMember(Connection c)
    {
        lock (_lock) if (GuildOf(PidOf(c)) is { } g) TellAll(g, 0, Changed, g.Id, new LuaTable().Set("pid", PidOf(c)).Set("camp", (long)SideOf(c)));
    }
}
