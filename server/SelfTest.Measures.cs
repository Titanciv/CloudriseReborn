namespace CloudriseReborn;

static partial class SelfTest
{
    /// <summary>How long a boss was meant to last, from made-up tables of the original server.</summary>
    static void MeasureRules(string folder)
    {
        Expect(Content.CurveOf("5=3;6=4;10=7", [1, 1.5, 2, 2.5, 3, 4]) is [1, 1.5, 2, 2.5, 3, 4, 4, 4, 4, 7, 7.7, ..] && Content.CurveOf("10=1;12=1.1", null) is [1, .., 1.1] and { Length: 20 } && Content.CurveOf("", null).All(v => v == 1),
            "Measures: a curve that begins with five players goes on below it, and one that ends stays as it is or grows with the group");
        string zip = Path.Combine(folder, "measures.zip");
        using (var z = System.IO.Compression.ZipFile.Open(zip, System.IO.Compression.ZipArchiveMode.Create))
        {
            void Put(string name, string text) { using var w = new StreamWriter(z.CreateEntry("data/tables/npc/" + name).Open()); w.Write(text); }
            const string Own = "ID\tdifficulty\tprop_num_npc_tpl\tprop_base_lv_ini\tprop_num_npc_tpl_lv\tprop_num_prior_time\tprop_num_prior_k_hp_max\tprop_num_prior_k_endure\tprop_num_prior_t\tprop_num_prior_damage_t_coef\tprop_num_prior_damage_dps_coef\tprop_num_prior_damage_t_vaviable\n";
            Put("npc_numeric.tab", Own + "\t\tnone\t1\t-1\t-1\t1\t1\t-1\t1\t1\t\n5663\t3\tsmall\t74\t60\t\t\t0.9\t\t\t\t5=1;10=2\n73\t4\tlarge\t109\t\t\t\t\t\t0.5\t\t\n73\t5\tlarge\t109\t300\t100\t2\t\t0\t\t3\t\n73\t6\tunknown\t1\t\t\t\t\t\t\t\t\n70\t3\tsmall\t74\t60\t\t\t\t\t\t\t\n");
            Put("numeric_tpl/tpl_manage.tab", "tpl_name\ttpl_lv_file\ttpl_base_file\nsmall\tlevels\tworth\nlarge\tlevels\tworth\n");
            Put("numeric_tpl/levels.tab", "lv\tprop_num_base_tpl_lv\n1\t1\n74\t40\n109\t110\n");
            Put("numeric_tpl/tpl_base/worth.tab", "tpl_lv\tprop_num_base_dps_dps\tprop_num_base_dps_t\n1\t10\t10\n60\t100\t20\n110\t200\t50\n");
            const string Kind = "tpl_lv\tintensity\tprop_num_tpl_time\tprop_num_tpl_k_endure\tprop_num_tpl_t\tprop_num_tpl_damage_t_coef\tprop_num_tpl_damage_dps_coef\tprop_num_tpl_dps_variable\tprop_num_tpl_hp_vaviable\tprop_num_tpl_damage_t_vaviable\tprop_num_tpl_damage_dps_vaviable\n";
            Put("numeric_tpl/tpl_npc/small.tab", Kind + "1\tELITE\t20\t1\t1\t1\t1\t5=3\t\t\t\n1\tBOSS\t200\t0.8\t1\t1\t1\t5=3;10=7\t5=1;10=0.9\t5=1\t5=1;10=1.2\n");
            Put("numeric_tpl/tpl_npc/large.tab", Kind + "1\tBOSS\t600\t0.5\t2\t1\t1\t10=6;20=14\t10=1;20=0.8\t10=1;20=1.5\t10=1;20=1.2\n200\tBOSS\t300\t1\t2\t1\t1\t10=6;20=14\t10=1;20=0.8\t10=1;20=1.5\t10=1;20=1.2\n");
        }
        using var tables = Original.Open(zip)!;
        var (all, crowds) = Content.MeasureContent(tables, tid => tid is 5663 or 73);
        static long Key(int tid, int mode) => ((long)mode << 32) + tid;
        Expect(all.Keys.SequenceEqual([Key(5663, 3), Key(73, 4), Key(73, 5)]) && all[Key(5663, 3)] is { Effort: 144, Tank: 0.2, OnTank: 1, OnOthers: 1 } known && all[Key(73, 4)] is { Effort: 300, Tank: 0.5, OnTank: 0.5 }
            && all[Key(73, 5)] is { Effort: 200, Tank: 0, OnOthers: 3 } && crowds[known.Crowd].OnTank is [1, 1, 1, 1, 1, .., 2], $"Measures: what a row leaves out comes from its template, and its shares multiply those ({string.Join(", ", all.Values)})");
        Origin.ForTest(new([], [], []) { Measures = all, Crowds = crowds });
        var (boss, large) = (Measures.Of(5663, 3)!, Measures.Of(73, 4)!);
        static bool Near(double a, double b) => Math.Abs(a - b) < 0.01;
        Expect(Near(boss.Health(10), 61 * 10 / 60.0) && Near(boss.Health(5), 61 * 10 / 60.0 * 3.2 / (7.2 * 0.9)) && Near(large.Health(10), 61 * 10 / 60.0 * 300 * 6.5 / (144 * 0.9 * 7.2)) && Measures.Of(73, 6) is null && Measures.Of(70, 3) is null,
            $"Measures: one recording says what they are worth ({boss.Health(10):0.00}, {boss.Health(5):0.00}, {large.Health(10):0.00})");
        Expect(Near(boss.OnTank(10), 1) && Near(boss.OnTank(5), 0.5) && Near(boss.OnOthers(5), 1 / 1.2) && Near(large.OnTank(20), 0.5 * 1.5 / 2) && Near(large.OnOthers(3), 1 / 1.2), "Measures: a boss hits a large group harder, by the same recording");
        // On a boss himself
        var npc = new Quests.Npc(73, 1, 0, 0, 0, 0, [], Levels.Last) { Boss = true, Size = 60, Foe = 1000, Planned = large };
        var enemy = new Enemy(npc, 5, 5) { For = 10 };
        Expect(Near(enemy.MaxHp / Stats.EnemyHealth(Levels.Last) / 60, large.Health(10)) && Near(new Enemy(npc with { Planned = null }, 5, 5) { For = 10 }.MaxHp / Stats.EnemyHealth(Levels.Last) / 60, 10), "Measures: a boss has the health planned for so many players, without the tables the same for each");
        var whole = new Enemy(npc, 5, 5);
        Expect(Math.Abs(whole.Hp - whole.MaxHp) < 1, "Measures: and nobody begins with less than that");
    }
}
