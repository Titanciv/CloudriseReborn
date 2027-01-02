namespace CloudriseReborn;

/// <summary>
/// Shooting at what the cross in the middle of the screen points at: snowballs, the pumpkins of Halloween, the guns of several small games, ballistas and cannons of some bosses. 114 skills of the client do
/// it. The client that shoots works out by itself where the cross points and only tells that point (message 291). From where the shot flies, how often, and what, stands in the row and in the program of
/// the skill (StartAimAttack, LaunchAimedEffect and LaunchAimedProjectile of combat/combat_interface). Who is hit is decided here, and everybody else gets to see the shot (173).
/// </summary>
sealed partial class Fight
{
    /// <summary>For everybody who sees a player, but not for himself: his own client knows it already.</summary>
    public Action<int, long, object?[]>? TellsOthers { get; set; }

    /// <summary>A player has shot. Number: when the skill has begun by the clock of his client, and which of its shots it is. Time: that of his last step, by the same clock.</summary>
    public void Aimed(long pid, long number, long time, double x, double y, double z)
    {
        lock (_lock)
            if (_stage is not null && double.IsFinite(x + y + z) && where(pid) is { } at && Math.Abs(x - at.X) + Math.Abs(y - at.Y) + Math.Abs(z - at.Z) < Stage.FarthestAim) _stage.Aimed(pid, number, time, new(x, y, z));
    }

    sealed partial class Stage
    {
        public const double FarthestAim = 100_000;
        /// <summary>A shot that hits whoever stands in its way at once. Far: how far it goes before a wall stops it, as far as the client has seen.</summary>
        public sealed record Ray(Spot From, double Pitch, double Far);

        public void Aimed(long pid, long number, long time, Spot to)
        {
            // Another skill has begun meanwhile, or this one was refused
            if (_figures.GetValueOrDefault(pid)?.Using is { Over: false } act && number - (act.Told << 8) is > 0 and < 100_000 and var which) Safely(act.Program, () => act.Aimed(which, time, to));
        }

        // The place of a player comes a moment later than his shot, and the one he shoots at has moved on. An estimate
        const double Forgiven = 40, BehindAim = 150;

        /// <summary>Whom a ray hits: the first in its way, or everybody if it goes through them. Where it has hit stands in the effect, for programs that ask for it.</summary>
        static List<Figure> Struck(EffectAct e, Ray ray, IEnumerable<Figure> who, double reach, double wide, int most)
        {
            double turn = ray.From.W * Math.PI / 180, pitch = ray.Pitch * Math.PI / 180, flat = Math.Cos(pitch), up = Math.Sin(pitch), far = Math.Min(reach, ray.Far);
            var hit = new List<(Figure Who, double At)>();
            foreach (var f in who)
            {
                if (f.Real == e.Owner.Real) continue;
                var p = f.Spot;
                double ahead = (p.X - ray.From.X) * Math.Cos(turn) + (p.Y - ray.From.Y) * Math.Sin(turn), beside = Math.Abs((p.Y - ray.From.Y) * Math.Cos(turn) - (p.X - ray.From.X) * Math.Sin(turn));
                double body = f.Wide + wide + (f.IsPlayer ? Forgiven : 0), at = Math.Clamp(flat > 0.01 ? ahead / flat : 0, 0, far), high = ray.From.Z + up * at - p.Z;
                if (ahead < -body || ahead > far * flat + body || beside > body || high < -Forgiven - body * Math.Abs(up) || high > f.High + Forgiven + body * Math.Abs(up)) continue;
                hit.Add((f, at));
                e.Marks[f.Uid] = new(ray.From.X + Math.Cos(turn) * flat * at, ray.From.Y + Math.Sin(turn) * flat * at, ray.From.Z + up * at);
            }
            return [.. hit.OrderBy(h => h.At).Take(most).Select(h => h.Who)];
        }

        public sealed partial class EffectAct
        {
            public Ray? Ray { get; init; }
            /// <summary>Where a ray has hit whom.</summary>
            public readonly Dictionary<long, Spot> Marks = [];
        }

        public sealed partial class SkillAct
        {
            sealed record Aiming(object Does, object? With, object? Also, double Every, long Times, long Since, long Before) { public long First; }
            readonly Queue<(long Which, long Time, Spot To)> _early = [];
            Aiming? _aims;
            (Spot To, long Time)? _shot; // the one its program works on in this moment
            long _aimed;
            int _thrown;
            const int Tolerated = 60;

            /// <summary>From now on the shots of the client count: what happens with each, in milliseconds how far apart they are at least, and how many there are (0: as long as the skill lasts).</summary>
            public void Aims(object does, object? with, object? also, double every, long times)
            {
                _aims = new(does, with, also, every, times, Clock, _aimed);
                while (_early.TryDequeue(out var shot)) Aimed(shot.Which, shot.Time, shot.To);
            }

            public void Aimed(long which, long time, Spot to)
            {
                if (_aims is not { } aims) { if (_early.Count < 8) _early.Enqueue((which, time, to)); return; } // the client is a little ahead
                // One after the other as the program says, by the clock of the client as well: they can arrive closer together than they have left.
                long nth = which - aims.Before - 1;
                if (which <= _aimed || aims.Times > 0 && nth >= aims.Times || aims.Every == 0 && nth > 0) return;
                if (nth > 0 && aims.Every > 0 && nth * aims.Every > Math.Min(time - aims.First + Tolerated, Clock - aims.Since + MostHaste)) return;
                if (_aimed == aims.Before) aims.First = time;
                _aimed = which;
                var from = Beginning(null);
                var (yaw, pitch) = Towards(from, to);
                S.F.TellsOthers?.Invoke(Owner.Scene, Owner.Real.Uid, [173L, Owner.Real.Uid, (Seen << 8) + which, Math.Min(Seen + Math.Max(0, time - Started), Now), to.X, to.Y, to.Z]);
                _shot = (to, time);
                try { Call(aims.Does, this, It, Owner, yaw, pitch, to.Copy(), aims.With, aims.Also, which, time); }
                finally { _shot = null; }
            }
            public object? AimedAt => _shot?.Time;

            static (double Yaw, double Pitch) Towards(Spot from, Spot to) => (Math.Atan2(to.Y - from.Y, to.X - from.X) * 180 / Math.PI, Math.Atan2(to.Z - from.Z, from.Way(to)) * 180 / Math.PI);

            /// <summary>Where a shot begins: beside him, as his row or the program says, and further away for somebody who has grown.</summary>
            Spot Beginning(object? beside)
            {
                beside ??= Row["aim_offset_male"];
                double size = Lua.Number(Owner.Property(216)) is { } n && Lua.Real(n) > 0 ? Lua.Real(n) : 1;
                return beside is Spot s ? Ahead(Owner.Spot, s.X * size, s.Y * size, s.Z * size) : Ahead(Owner.Spot, In(beside, 1) * size, In(beside, 2) * size, In(beside, 3) * size);
            }

            /// <summary>The way of a shot, turned and raised by what the program says.</summary>
            (Spot From, double Pitch, double Far) Way(double turn, double raise, object? beside, Spot? to)
            {
                to ??= _shot!.Value.To;
                var from = Beginning(beside);
                var (yaw, pitch) = Towards(from, to);
                from.W = (yaw + turn + 360) % 360;
                return (from, pitch + raise, from.Far(to) + BehindAim);
            }

            // Both get the same along: what, how far it is turned and raised, from where beside him, to which place, and what its program hears or has instead of its row.

            /// <summary>LaunchAimedEffect: it strikes at once. Without a shot of the client it goes to whom the skill is meant for.</summary>
            public Item? Strikes(object?[] a)
            {
                if (_shot is null) return S.Launch(Owner, (int)N(a, 1), S.Of(Target) ?? Owner.Target, Aim, null, null, this)?.It as Item;
                var (from, pitch, far) = Way(D(a, 2), D(a, 3), V(a, 4), V(a, 5) as Spot);
                return S.Launch(Owner, (int)N(a, 1), null, from, V(a, 6) as Lua.Table, V(a, 7) as Lua.Table, this, ray: new(from, pitch, far))?.It as Item;
            }

            /// <summary>LaunchAimedProjectile: something flies there, and falls if it is heavy.</summary>
            public void Throws(object?[] a)
            {
                int tid = (int)N(a, 1);
                if (_shot is null || S.Row(Owner.Real.Uid, "projectile", tid) is not { } row) { S.Tell(_shot is null ? $"{Program}: something is thrown without a shot" : $"projectile {tid} has no row"); return; }
                row = row.Copy(true);
                foreach (var (key, value) in (V(a, 7) as Lua.Table)?.Pairs() ?? []) row[key] = value;
                var (from, pitch, _) = Way(D(a, 2), D(a, 3), V(a, 4), V(a, 5) as Spot);
                _thrown++;
                S.Soon(new ShotAct(S, Owner, tid, row, from, pitch, null, V(a, 6) as Lua.Table, this, (Seen << 9) + _thrown) { Mine = (Started << 9) + _thrown }.Begin);
            }
        }
    }
}
