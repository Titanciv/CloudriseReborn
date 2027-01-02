namespace CloudriseReborn;

static partial class SelfTest
{
    /// <summary>The decorations of the towns come and go with their festivals.</summary>
    static void Festive()
    {
        const int Cloudrise = 14;
        string[] There(int map, int month, int day, int year = 2027) => [.. Decorations.On(map, new DateTime(year, month, day))!.Hash.Where(z => z.Value is true).Select(z => (string)z.Key).Order(StringComparer.Ordinal)];
        Expect(There(Cloudrise, 1, 2) is [] && There(3, 6, 1) is [] && Decorations.On(2, DateTime.Now) is null, "Festivals: on an ordinary day nothing of them hangs in the towns");
        Expect(There(Cloudrise, 4, 10) is ["kite"] && There(Cloudrise, 7, 30) is ["bugmen", "tongxinjie"] && There(3, 10, 10) is ["dianqing"] && There(Cloudrise, 10, 21) is [], "Festivals: each at its time");
        // 6 February 2027 and 26 January 2028 are new year in China, the festival of the lanterns is fifteen days later
        Expect(There(Cloudrise, 2, 6) is ["xnewyear"] && There(4, 1, 27) is ["newyear"] && There(4, 1, 26) is [] && There(Cloudrise, 2, 22) is ["xnewyear"] && There(Cloudrise, 2, 23) is [] && There(4, 1, 20, 2028) is ["newyear"], "Festivals: the new year moves with the moon");
    }
}
