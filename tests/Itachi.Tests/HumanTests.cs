using Itachi.Core.Mind;

namespace Itachi.Tests;

/// <summary>How ITACHI reads people: the sums they say out loud, the times they name, the words they mis-type.</summary>
public class HumanTests
{
    [Theory]
    [InlineData("20% off 500", 400)]
    [InlineData("20 percent off 500", 400)]
    [InlineData("what is 15% tip on 2000", 300)]
    [InlineData("average of 4, 6, 8", 6)]
    [InlineData("average of 10, 20", 15)]
    [InlineData("5 factorial", 120)]
    [InlineData("0 factorial", 1)]
    [InlineData("square of 12", 144)]
    [InlineData("cube of 5", 125)]
    [InlineData("double of 12", 24)]
    [InlineData("triple of 7", 21)]
    [InlineData("half of 10", 5)]
    public void Spoken_sums_are_exact(string said, double want) => Assert.Equal(want, Sums.Read(said)!.Value.Value, 9);

    [Theory]
    [InlineData("60 mph to km/h", 96.56064)]
    [InlineData("100 km/h to mph", 62.137119223)]
    [InlineData("10 knots to m/s", 5.14444)]
    [InlineData("1 acre to sq m", 4046.8564224)]
    [InlineData("100 sq ft to sq m", 9.290304)]
    [InlineData("1 hectare to sq m", 10000)]
    [InlineData("1 dozen to units", 12)]
    [InlineData("3 scores to units", 60)]
    public void Speed_area_and_counts_convert(string said, double want) => Assert.Equal(want, Units.Read(said)!.Value.Value, 9);

    static DateTimeOffset Local(DateTime d) => new(d, TimeZoneInfo.Local.GetUtcOffset(d));
    static readonly DateTimeOffset Now = Local(new DateTime(2026, 12, 18, 15, 10, 0)); // Friday, mid-afternoon

    [Theory]
    [InlineData("remind me at midnight", 2026, 12, 19, 0, 0)]
    [InlineData("at noon", 2026, 12, 19, 12, 0)]
    [InlineData("next week", 2026, 12, 25, 21, 0)]
    [InlineData("yesterday", 2026, 12, 17, 21, 0)]
    public void Named_times_are_read(string said, int y, int mo, int d, int h, int mi)
    {
        var (at, _, _) = When.Parse(said, Now);
        Assert.Equal(new DateTime(y, mo, d, h, mi, 0), at!.Value.LocalDateTime);
    }

    [Theory]
    [InlineData("wether", "weather")]
    [InlineData("weathr", "weather")]
    [InlineData("volum", "volume")]
    [InlineData("hlp", "help")]
    [InlineData("setings", "settings.open")]
    [InlineData("news", "news")]
    public void Mis_typed_words_still_land(string said, string intent) => Assert.Equal(intent, Router.Read(said)!.Name);

    [Theory]
    [InlineData("xyzzy")]
    [InlineData("remindr me later")]
    public void Fuzzy_does_not_guess(string said) => Assert.Null(Router.Read(said));

    [Fact] public void Mute_is_mis_typed_too()
    {
        var i = Router.Read("mut");
        Assert.Equal("volume", i!.Name);
        Assert.Equal("mute", i["dir"]);
    }

    [Theory]
    [InlineData("latest news")]
    [InlineData("aaj ki khabar")]
    [InlineData("आज की खबर")]
    public void News_is_understood(string said) => Assert.Equal("news", Router.Read(said)!.Name);

    [Fact] public void News_keeps_its_topic() => Assert.Equal("cricket", Router.Read("news about cricket")!["q"]);

    [Theory]
    [InlineData("how much free space is left")]
    [InlineData("disk space")]
    [InlineData("system info")]
    public void Pc_info_is_understood(string said) => Assert.Equal("pcinfo", Router.Read(said)!.Name);

    [Theory]
    [InlineData("good night")]
    [InlineData("bye")]
    [InlineData("goodbye")]
    public void Goodbyes_end_the_day(string said) => Assert.Equal("rest", Router.Read(said)!.Name);
}
