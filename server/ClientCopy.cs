using System.Buffers.Binary;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;

namespace CloudriseReborn;

/// <summary>
/// The tables of the western client know a whole region more than it has maps for: Wild Wolf Plateau with its quests, people and dungeons never opened. An installed client of the later version has these maps, in the
/// same form. This makes a copy of the western client in a folder of its own and adds what is missing there. Neither of the two games is changed: the large archives are only linked, which takes no room, what is new
/// lies in archives of its own (data200 and on), and a new list names everything. Only files go in, no program is changed. See docs/03-Systems/Later-Maps.md.
/// </summary>
static class ClientCopy
{
    const int FirstOwn = 200, LastOwn = 255;
    const long Spare = 10_000_000_000; // bytes that stay free on the disk
    /// <summary>Whether an archive is one this has written. Those of the game end at data099.</summary>
    public static bool IsOwn(string archive) => Path.GetFileName(archive) is ['d', 'a', 't', 'a', '2', _, _];

    /// <summary>
    /// The file that tells whether a client has a map: its heights, without which nobody can take a step there. A map can have several forms, such as "m45#core". They look the same, but each has heights of its own.
    /// </summary>
    public static string HeightsOf(string map) => $"asset/hmaps/{map}/info.block";
    /// <summary>Where the textures of the ground are, which no file names.</summary>
    static readonly string[] Ground = ["asset/maps/textures/"];

    /// <summary>Version 4.0. The western game breaks off while it loads this map, seen in the real client on 2027-01-02.</summary>
    static readonly string[] Unfit = ["m70"];

    /// <summary>The maps the tables of the first client name, that it does not have and the second one has.</summary>
    public static string[] Missing(Predicate<string> has, Predicate<string> other, IEnumerable<string> named) =>
        [.. named.Where(m => m != "" && !Unfit.Contains(m.Split('#')[0]) && !has(HeightsOf(m)) && other(HeightsOf(m))).Distinct().Order(StringComparer.Ordinal)];

    /// <summary>Beside the archives of a copy: the game it was made from.</summary>
    const string Note = "made-from.txt";
    public static string OriginOf(string client) => Path.Combine(client, "data", Note) is var note && File.Exists(note) ? File.ReadAllText(note).Trim() : client;

    /// <summary>The option --add-maps (FOLDER). The last line says where the copy is, for the script that starts this.</summary>
    public static int Run(string client, string? later, string target, string data)
    {
        string west = OriginOf(client);
        if (!ClientFolder.IsClient(west)) { Console.Error.WriteLine($"The game this copy was made from is not there any more: {west}"); return 2; }
        if (later is null) { Console.Error.WriteLine("No later version of the game was found. Install one, or name its folder as secondClient in data/server.json"); return 2; }
        if (target.Length == 0 || target.StartsWith("--", StringComparison.Ordinal))
            target = string.Equals(Path.GetPathRoot(Path.GetFullPath(data)), Path.GetPathRoot(west), StringComparison.OrdinalIgnoreCase) ? Path.Combine(data, "game") : Path.Combine(Path.GetPathRoot(west)!, "CloudriseReborn-Game");
        try
        {
            if (Make(west, later, target, Program.Log) is not { } made) return 1;
            ClientFolder.Remember(target, data);
            Program.Log($"{made.Maps.Length} maps are in the copy now: {made.Files} files with {made.Bytes / 1_000_000} MB in {made.Archives} archives");
            Console.WriteLine($"copy: {Path.GetFullPath(target)}");
            return 0;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or InvalidDataException) { Console.Error.WriteLine(e.Message); return 1; }
    }

    public sealed record Made(string[] Maps, int Files, long Bytes, int Archives);

    /// <summary>Makes the copy, or brings it up to date. Null and a line in the log if it cannot be done.</summary>
    /// <param name="named">The names of all maps, out of the tables of the first game. The other values are for the self-test.</param>
    public static Made? Make(string west, string later, string target, Action<string> say, IEnumerable<string>? named = null, long spare = Spare)
    {
        (west, later, target) = (Path.GetFullPath(west), Path.GetFullPath(later), Path.GetFullPath(target));
        if (Inside(target, west) || Inside(target, later)) { say("The copy needs a folder outside of both games"); return null; }
        if (!string.Equals(Path.GetPathRoot(target), Path.GetPathRoot(west), StringComparison.OrdinalIgnoreCase)) { say($"The copy has to lie on the same drive as the game: {Path.GetPathRoot(west)}"); return null; }
        var (first, second) = (new GameArchive(west), new GameArchive(later));
        named ??= new ClientTables(first.Read("data/caches/all_tables.new_cache")).Load(new() { ["scene"] = 3 })["scene"].Values.OfType<Dictionary<object, object?>>().Select(s => s.GetValueOrDefault("map") as string ?? "");
        string[] maps = Missing(first.Lists, n => second.Find(n) is not null, named);
        if (maps.Length == 0) { say("The game has all the maps its tables name"); return null; }
        say($"{maps.Length} maps the game only knows by name: {string.Join(", ", maps)}");
        var needed = Needs(first, second, [.. maps.SelectMany(m => new[] { $"/{m}/", $"/{m.Split('#')[0]}/" }).Distinct()], Ground);
        long bytes = needed.Sum(n => (long)second.Find(n)!.Size), free = new DriveInfo(Path.GetPathRoot(target)!).AvailableFreeSpace;
        say($"{needed.Length} files with {bytes / 1_000_000} MB, {free / 1_000_000_000} GB are free");
        if (free < bytes + spare) { say($"Too little room: it takes {(bytes + spare) / 1_000_000_000} GB"); return null; }
        string data = Path.Combine(target, "data");
        Directory.CreateDirectory(data);
        int copied = CopySmall(west, target, 0);
        foreach (var archive in new DirectoryInfo(Path.Combine(west, "data")).GetFiles("data*"))
            if (Path.Combine(data, archive.Name) is var link && !File.Exists(link)) Link(link, archive.FullName);
        say($"{copied} small files copied, the archives are linked");
        foreach (var old in Directory.GetFiles(data, "data*").Where(IsOwn)) File.Delete(old);
        int archives = ArchiveFiles.Write(data, FirstOwn, LastOwn, [.. needed.Select(n => (second.Find(n)!.Sha, (Func<byte[]>)(() => second.Raw(n)))).DistinctBy(f => f.Item1)]);
        File.WriteAllText(Path.Combine(data, Note), west);
        // The list last: without it the game does not start, so a copy that was broken off is never taken for a whole one
        File.WriteAllBytes(Path.Combine(data, "_index"), ArchiveFiles.Wrap(ArchiveFiles.Extend(first.List, needed.Select(n => (second.Find(n)!.Sha, n)))));
        var made = new GameArchive(target);
        foreach (var n in needed.Where((_, i) => i % Math.Max(1, needed.Length / 200) == 0))
            if (!made.Read(n).AsSpan().SequenceEqual(second.Read(n))) { File.Delete(Path.Combine(data, "_index")); say($"{n} came out different, the copy is not usable"); return null; }
        return new(maps, needed.Length, bytes, archives);
    }

    static bool Inside(string folder, string of) => (folder + Path.DirectorySeparatorChar).StartsWith(of.TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);

    /// <summary>Everything of the game but its archives, its editor and what it has written itself.</summary>
    static int CopySmall(string from, string to, int depth)
    {
        Directory.CreateDirectory(to);
        int copied = 0;
        foreach (var f in new DirectoryInfo(from).GetFiles())
        {
            string here = Path.Combine(to, f.Name);
            if (File.Exists(here) && new FileInfo(here).Length == f.Length && File.GetLastWriteTimeUtc(here) >= f.LastWriteTimeUtc) continue;
            f.CopyTo(here, true);
            copied++;
        }
        foreach (var d in new DirectoryInfo(from).GetDirectories())
            if (depth > 0 || d.Name.ToLowerInvariant() is not ("data" or "tools" or "screenshot" or "screenshots" or "patch")) copied += CopySmall(d.FullName, Path.Combine(to, d.Name), depth + 1);
        return copied;
    }

    /// <summary>A second name for the same file, which takes no room.</summary>
    static void Link(string link, string of)
    {
        if (!OperatingSystem.IsWindows()) { File.CreateSymbolicLink(link, of); return; }
        if (!CreateHardLinkW(link, of, 0)) throw new IOException($"{Path.GetFileName(of)} cannot be linked: {Marshal.GetLastPInvokeErrorMessage()}");
    }
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)] static extern bool CreateHardLinkW(string link, string of, nint security);

    // What a file can be called in others, and which files name others. Pictures, heights and movements do not.
    const string Kinds = "model|dds|tga|png|jpg|bmp|psd|mtl|tmtl|fc|srt|pkfx|pkat|pkmm|hkt|hka|hkc|hks|hkx|prefab|texanim|ani|avatar|blast|bank|xml|tab|mesh|graph|gif|bk2|vtc|luac|lua|mat|action|act|wav|ogg|fbx|apb|apx|cubemap|txt|ini|lst";
    static readonly HashSet<string> Naming = ["model", "mesh", "mtl", "tmtl", "fc", "srt", "pkfx", "pkat", "pkmm", "prefab", "texanim", "avatar", "blast", "xml", "tab", "vtc", "hks", "hkc", "mat", "ini", "lst", "act", "ani", "graph"];
    static readonly string[] Pictures = ["tga", "png", "jpg", "bmp", "psd"]; // what a file calls them, in the archives all of them are .dds
    static readonly Regex Name = new(@"[A-Za-z0-9_@#\-\x80-\xFF][A-Za-z0-9_ @#&+~!\-./\\()\x80-\xFF]{1,220}?\.(?:" + Kinds + @")(?![A-Za-z0-9_])", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Compiled);
    const string Nothing = "DA39A3EE5E6B4B0D3255BFEF95601890AFD80709"; // what the archives call a file without content
    const int Largest = 60_000_000; // no file that names others is larger

    /// <summary>
    /// What belongs to some folders and the first client does not have: their files, what those name, what those name again, and everything of the same name with another ending.
    /// What it has stays as it is, except in these folders and where it only has an empty file. There the later version has repaired things: in the western client a floor of map d63 has an empty body, so everybody falls through it.
    /// </summary>
    public static string[] Needs(GameArchive first, GameArchive second, string[] folders, string[] roots)
    {
        var exact = second.Names.ToDictionary(n => n, n => n, StringComparer.OrdinalIgnoreCase);
        var family = second.Names.ToLookup(Stem);
        var found = new HashSet<string>(StringComparer.Ordinal);
        var open = new Queue<string>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        bool Own(string name) => folders.Any(f => name.Contains(f, StringComparison.OrdinalIgnoreCase));
        void Take(string name) { if ((first.ShaOf(name) is not { } sha || (Own(name) || sha.Equals(Nothing, StringComparison.OrdinalIgnoreCase)) && sha != second.ShaOf(name)) && second.Find(name) is not null && found.Add(name)) open.Enqueue(name); }
        foreach (var n in second.Names)
            if (Own(n) || roots.Any(r => n.StartsWith(r, StringComparison.OrdinalIgnoreCase))) Take(n);
        while (open.TryDequeue(out var here))
        {
            foreach (var brother in family[Stem(here)]) Take(brother);
            if (!Naming.Contains(Ending(here)) || second.Find(here)!.Size >= Largest) continue;
            string beside = here[..(here.LastIndexOf('/') + 1)];
            foreach (Match m in Name.Matches(Encoding.Latin1.GetString(second.Read(here))))
            {
                string text = m.Value.Replace('\\', '/').TrimStart('.', '/', ' ');
                if (seen.Add(text + "|" + beside) && Resolve(text, beside) is { } name) Take(name);
            }
        }
        return [.. found.Order(StringComparer.Ordinal)];

        // As it stands there, from "asset" on, or beside the file that names it
        string? Resolve(string text, string beside)
        {
            if (text.LastIndexOf("asset/", StringComparison.OrdinalIgnoreCase) is > 0 and var at) text = text[at..];
            foreach (var t in Pictures.Contains(Ending(text)) ? new[] { text, text[..(text.LastIndexOf('.') + 1)] + "dds" } : [text])
                foreach (var whole in (string[])[t, "asset/" + t, beside + t, beside + t[(t.LastIndexOf('/') + 1)..], "data/" + t])
                    if (exact.TryGetValue(whole, out var name))
                    {
                        // The first client can have a model without the body the later one gives it
                        if (first.Lists(name)) foreach (var brother in family[Stem(name)]) Take(brother);
                        return name;
                    }
                    else if (first.Lists(whole)) return null;
            return null;
        }
        static string Ending(string name) => name.LastIndexOf('.') is > 0 and var i ? name[(i + 1)..].ToLowerInvariant() : "";
        static string Stem(string name) => (name.LastIndexOf('.') is > 0 and var i && i > name.LastIndexOf('/') ? name[..i] : name).ToLowerInvariant();
    }
}

/// <summary>
/// The archives of one installed client as they are, read only. A name in the list (_index) leads to the SHA-1 of a file, and the heads of data000 and so on say where that one lies. Names are kept byte for byte, because
/// some are Chinese (GBK). What the maker has encrypted has another mark than 1 and is not there for us.
/// </summary>
sealed class GameArchive
{
    public sealed record Spot(string Sha, string Archive, uint At, uint Size);

    readonly Dictionary<string, string> _names = new(StringComparer.OrdinalIgnoreCase);
    readonly Dictionary<string, Spot> _spots = new(StringComparer.OrdinalIgnoreCase);
    public readonly byte[] List;

    public GameArchive(string client)
    {
        string data = Path.Combine(client, "data");
        List = ArchiveFiles.Unwrap(File.ReadAllBytes(Path.Combine(data, "_index")));
        foreach (var line in Encoding.Latin1.GetString(List).Split('\n')) if (line.TrimEnd('\r').Split('\t') is [var sha, var name]) _names[name] = sha;
        foreach (var archive in Directory.GetFiles(data, "data*").Order(StringComparer.Ordinal))
        {
            using var s = Open(archive);
            var table = new byte[ArchiveFiles.TableSize];
            if (s.Read(table, 0, 4) != 4 || Encoding.ASCII.GetString(table, 0, 4) != ArchiveFiles.Mark) continue;
            for (uint at = 4; at != 0 && at + table.Length <= s.Length;)
            {
                s.Position = at;
                s.ReadExactly(table);
                if (Encoding.ASCII.GetString(table, 0, 4) != ArchiveFiles.TableMark) break;
                at = BinaryPrimitives.ReadUInt32LittleEndian(table.AsSpan(4));
                for (int i = 8; i < table.Length; i += 32)
                {
                    var e = table.AsSpan(i, 32);
                    if (e[31] != 1 || ArchiveFiles.Checksum(e[..28]) != BinaryPrimitives.ReadUInt16LittleEndian(e[28..])) continue;
                    string sha = Convert.ToHexStringLower(e[..20]);
                    _spots.TryAdd(sha, new(sha, archive, BinaryPrimitives.ReadUInt32LittleEndian(e[20..]), BinaryPrimitives.ReadUInt32LittleEndian(e[24..])));
                }
            }
        }
    }

    static FileStream Open(string archive) => File.Open(archive, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
    public IEnumerable<string> Names => _names.Keys;
    /// <summary>Whether it knows the name, also of a file it cannot read.</summary>
    public bool Lists(string name) => _names.ContainsKey(name);
    public string? ShaOf(string name) => _names.GetValueOrDefault(name);
    public Spot? Find(string name) => _names.TryGetValue(name, out var sha) ? _spots.GetValueOrDefault(sha) : null;

    /// <summary>The file as it lies in the archive.</summary>
    public byte[] Raw(string name)
    {
        var spot = Find(name) ?? throw new InvalidDataException($"{name} is not in the archives");
        using var s = Open(spot.Archive);
        var raw = new byte[spot.Size];
        s.Position = spot.At;
        s.ReadExactly(raw);
        return raw;
    }
    public byte[] Read(string name) => ArchiveFiles.Unwrap(Raw(name));
}

/// <summary>Files in the form of the game's archives: a head with a checksum, blocks of 512 KB, and around them the archives with their tables.</summary>
static class ArchiveFiles
{
    public const string Mark = "ZFS\0", TableMark = "[IX]";
    public const int TableSize = 0x20008;
    const int PerTable = 0x1000, Block = 0x80000, Chunk = 0x40000, Head = 0x20;
    const long LargestArchive = 900_000_000;

    static readonly ushort[] Steps = [.. Enumerable.Range(0, 256).Select(n => { uint c = (uint)n; for (int i = 0; i < 8; i++) c = (c & 1) != 0 ? c >> 1 ^ 0xA001 : c >> 1; return (ushort)c; })];
    /// <summary>CRC-16/ARC.</summary>
    public static ushort Checksum(ReadOnlySpan<byte> d) { ushort c = 0; foreach (byte b in d) c = (ushort)(c >> 8 ^ Steps[(c ^ b) & 255]); return c; }

    /// <summary>
    /// Oodle: u32 raw size, from 0x20 one u32 per block with its packed size, then per block: u32 raw size, data. A block can also be left as it is, each chunk of it begins with CC 06 then.
    /// LZMA: u32 size without the first 32 bytes, at 0x20 u32 raw size, at 0x38 u32 block size, from 0x40 one u32 per block with its packed size, then the data.
    /// </summary>
    public static byte[] Unwrap(byte[] d)
    {
        if (d.Length <= Head) return [];
        uint U(int at) => BinaryPrimitives.ReadUInt32LittleEndian(d.AsSpan(at));
        if (U(0) == d.Length - Head)
        {
            var all = new byte[U(0x20)];
            int size = (int)U(0x38), count = (all.Length + size - 1) / size, from = 0x40 + 4 * count;
            for (int i = 0, at = 0; i < count; i++) { Lzma.Decompress(d.AsSpan(from, (int)U(0x40 + 4 * i)), all.AsSpan(at, Math.Min(size, all.Length - at))); at += size; from += (int)U(0x40 + 4 * i); }
            return all;
        }
        var r = new byte[U(0)];
        int blocks = (r.Length + Block - 1) / Block, o = Head + 4 * blocks, to = 0;
        for (int i = 0; i < blocks; i++)
        {
            int size = (int)U(Head + 4 * i), raw = (int)U(o);
            var here = d.AsSpan(o + 4, size - 4);
            if (here.Length == raw + 2 * ((raw + Chunk - 1) / Chunk) && here[0] == 0xCC && here[1] == 6)
                for (int k = 0, at = 0; at < raw; k++, at += Chunk) here.Slice(at + 2 * (k + 1), Math.Min(Chunk, raw - at)).CopyTo(r.AsSpan(to + at));
            else Oodle.Decompress(here, r.AsSpan(to, raw));
            to += raw;
            o += size;
        }
        return r;
    }

    /// <summary>A file of our own in the same form, its blocks marked as not packed.</summary>
    public static byte[] Wrap(byte[] content)
    {
        int blocks = (content.Length + Block - 1) / Block;
        using var m = new MemoryStream();
        m.Write(new byte[Head + 4 * blocks]);
        var sizes = new uint[blocks];
        for (int i = 0; i < blocks; i++)
        {
            int from = i * Block, raw = Math.Min(Block, content.Length - from);
            long began = m.Position;
            m.Write(BitConverter.GetBytes((uint)raw));
            for (int at = 0; at < raw; at += Chunk) { m.Write([0xCC, 6]); m.Write(content, from + at, Math.Min(Chunk, raw - at)); }
            sizes[i] = (uint)(m.Position - began);
        }
        var done = m.ToArray();
        void U(int at, uint value) => BinaryPrimitives.WriteUInt32LittleEndian(done.AsSpan(at), value);
        U(0, (uint)content.Length);
        U(8, (uint)DateTimeOffset.UtcNow.ToUnixTimeSeconds());
        U(0x10, (uint)done.Length);
        U(0x18, Block);
        BinaryPrimitives.WriteUInt16LittleEndian(done.AsSpan(0x1C), 4);
        BinaryPrimitives.WriteUInt16LittleEndian(done.AsSpan(0x1E), Checksum(done.AsSpan(0, 30)));
        for (int i = 0; i < blocks; i++) U(Head + 4 * i, sizes[i]);
        return done;
    }

    /// <summary>The list of a client with more names, sorted by their bytes as the game wants it.</summary>
    public static byte[] Extend(byte[] list, IEnumerable<(string Sha, string Name)> more)
    {
        var lines = new SortedDictionary<string, string>(StringComparer.Ordinal);
        foreach (var line in Encoding.Latin1.GetString(list).Split("\r\n", StringSplitOptions.RemoveEmptyEntries)) if (line.Split('\t') is [var sha, var name]) lines[name] = sha;
        foreach (var (sha, name) in more) lines[name] = sha.ToLowerInvariant();
        var text = new StringBuilder(list.Length + 1_000_000);
        foreach (var (name, sha) in lines) text.Append(sha).Append('\t').Append(name).Append("\r\n");
        return Encoding.Latin1.GetBytes(text.ToString());
    }

    /// <summary>Archives with one table each. Returns how many.</summary>
    public static int Write(string folder, int first, int last, IReadOnlyList<(string Sha, Func<byte[]> Raw)> files)
    {
        int archives = 0;
        for (int n = 0; n < files.Count;)
        {
            if (first + archives > last) throw new InvalidDataException("More files than the archives of a client can hold");
            using var s = new FileStream(Path.Combine(folder, $"data{first + archives++:000}"), FileMode.Create, FileAccess.Write);
            var table = new byte[TableSize];
            Encoding.ASCII.GetBytes(TableMark).CopyTo(table, 0);
            s.Write(Encoding.ASCII.GetBytes(Mark));
            s.Write(table);
            for (int i = 0; i < PerTable && n < files.Count && s.Position < LargestArchive; i++, n++)
            {
                var raw = files[n].Raw();
                var e = table.AsSpan(8 + 32 * i, 32);
                Convert.FromHexString(files[n].Sha).CopyTo(e);
                BinaryPrimitives.WriteUInt32LittleEndian(e[20..], (uint)s.Position);
                BinaryPrimitives.WriteUInt32LittleEndian(e[24..], (uint)raw.Length);
                BinaryPrimitives.WriteUInt16LittleEndian(e[28..], Checksum(e[..28]));
                e[31] = 1;
                s.Write(raw);
            }
            s.Position = 4;
            s.Write(table);
        }
        return archives;
    }
}
