namespace CloudriseReborn;

/// <summary>
/// What the programs of the client need for the small games (<see cref="Modes"/>). A map keeps a record of everybody in a game, and the board of the client shows it. A game has bars with skills of its
/// own, which a program or the rules put in the place of the usual one. Buffs a game has given somebody end with it.
/// </summary>
sealed partial class Fight
{
    /// <summary>A program has written something about a player into the record of a map: scene, record, key, value, player.</summary>
    public Action<int, string, string, object?, long>? Recorded { get; set; }

    readonly Dictionary<long, HashSet<int>> _ofGame = []; // the buffs a small game has given somebody

    /// <summary>A buff with everything its program does. Ms: 0 for as long as its table says, or until the game is over.</summary>
    public void GameBuff(long pid, int buff, int ms = 0)
    {
        lock (_lock)
        {
            (_ofGame.TryGetValue(pid, out var own) ? own : _ofGame[pid] = []).Add(buff);
            if (_stage is not null) _stage.Give(pid, buff, pid, ms); else Buffs.Give(pid, buff, 1, ms, pid);
        }
    }

    public void LoseGameBuff(long pid, int buff) { lock (_lock) { _ofGame.GetValueOrDefault(pid)?.Remove(buff); Buffs.Remove(pid, buff); } }

    /// <summary>A bar of skills in the place of his own, 0 for his own again.</summary>
    public void GameBar(long pid, int bar) { lock (_lock) _stage?.SetBar(pid, bar); }

    /// <summary>He is no longer in a small game: everything it has given him is gone.</summary>
    public void EndsGame(long pid)
    {
        lock (_lock)
        {
            if (_ofGame.Remove(pid, out var own)) foreach (int buff in own) Buffs.Remove(pid, buff);
            _stage?.SetBar(pid, 0);
        }
    }

    long[] PeopleOn(int scene) => playersOn(scene);

    /// <summary>What the record of a map says about a player.</summary>
    public object? RecordOf(int scene, string record, string key, long pid) { lock (_lock) return _stage?.RecordOf(scene, record, key, pid); }

    sealed partial class Stage
    {
        /// <summary>Who the record of a map is about: every player there.</summary>
        Lua.Table Recorded(int scene) => Lua.Table.Of([.. F.PeopleOn(scene).Select(p => (object?)p)]);
        readonly Dictionary<long, int> _bars = []; // those of the small games, by player

        public void SetBar(long pid, int bar)
        {
            if (bar == 0 ? !_bars.Remove(pid) : _bars.GetValueOrDefault(pid) == bar) return;
            if (bar != 0) _bars[pid] = bar;
            Reshape(pid);
        }

        /// <summary>SetTransFormBar of the programs. 1 puts a bar up, 2 takes it away, 4 puts another one in its place.</summary>
        void ChangeBar(long pid, long how, int bar)
        {
            if (how is 1 or 4) SetBar(pid, bar);
            else if (how == 2 && (bar == 0 || _bars.GetValueOrDefault(pid) == bar)) SetBar(pid, 0);
        }

        public object? RecordOf(int scene, string record, string key, long pid) => _sceneNotes.GetValueOrDefault((scene, Modes.Board.Value(record, pid, key)));
        void Record(int scene, string record, string key, object? value, long pid)
        {
            _sceneNotes[(scene, Modes.Board.Value(record, pid, key))] = value;
            F.Recorded?.Invoke(scene, record, key, value, pid);
        }
    }
}
