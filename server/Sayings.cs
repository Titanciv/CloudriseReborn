namespace CloudriseReborn;

/// <summary>What people say when somebody speaks to them and they have neither a quest nor goods for him (data/content/sayings.json, made by Content.Sayings.cs). Only known with the tables of the original.</summary>
static class Sayings
{
    public const string FileName = "sayings.json";

    /// <summary>One line, as the client translates it, and how often it comes compared to the others.</summary>
    public sealed record Line(string Text, int Weight);
    public sealed record Person(string Name, Line[] Lines);

    static readonly Lazy<Dictionary<int, Person>> Read = new(() => Content.Bytes(FileName) is null ? [] : Content.Load<Dictionary<int, Person>>(FileName));
    static readonly Setting<Dictionary<int, Person>?> Own = new(null);
    internal static void ForTest(Dictionary<int, Person>? people) => Own.Now = people;

    /// <summary>To the client: the channel of people who speak. The words appear above the head of whoever the link names, and in the chat.</summary>
    const int Speaks = 50;

    public static Person? Of(int tid) => (Own.Now ?? Read.Value).GetValueOrDefault(tid);

    /// <param name="roll">Between 0 and 1.</param>
    public static Line Choose(Person who, double roll)
    {
        double left = roll * who.Lines.Sum(l => l.Weight);
        foreach (var line in who.Lines) if ((left -= line.Weight) < 0) return line;
        return who.Lines[^1];
    }

    /// <summary>The message for the chat. The link is the one of the client's GetNpcLink.</summary>
    public static object?[] Say(Quests.Npc npc, Person who, Line line) => [World.ChatMessage, Speaks, $" [link type=\"npc\" pid=\"{npc.Uid}\" text=\"{who.Name.Replace("\\", "").Replace("\"", "").Replace("]", "")}\"] ", new LText(line.Text), null];
}
