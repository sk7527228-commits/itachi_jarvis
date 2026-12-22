using Itachi.Core.Mind;

namespace Itachi.Tests;

public class UnitTests
{
    [Theory]
    [InlineData("10 km to miles", 6.2137119223733)]
    [InlineData("10 km in miles", 6.2137119223733)]
    [InlineData("100 kg in pounds", 220.4622622)]
    [InlineData("6 feet to cm", 182.88)]
    [InlineData("10 miles to km", 16.09344)]
    [InlineData("1 quintal to kg", 100)]
    [InlineData("2 hours in minutes", 120)]
    [InlineData("90 minutes in hours", 1.5)]
    [InlineData("1 GB to MB", 1024)]
    [InlineData("500 MB in GB", 0.48828125)]
    [InlineData("1 kWh to joules", 3_600_000)]
    [InlineData("convert 5 inches to cm", 12.7)]
    [InlineData("1 stone to kg", 6.35029318)]
    public void Conversions_are_exact(string said, double want) => Assert.Equal(want, Units.Read(said)!.Value.Value, 9);

    [Theory]
    [InlineData("37 celsius to fahrenheit", 98.6)]
    [InlineData("32 fahrenheit to celsius", 0)]
    [InlineData("37°C to °F", 98.6)]
    [InlineData("100 celsius to kelvin", 373.15)]
    [InlineData("0 kelvin to celsius", -273.15)]
    public void Temperatures_are_exact(string said, double want) => Assert.Equal(want, Units.Read(said)!.Value.Value, 9);

    [Theory]
    [InlineData("10 km to kg")] // unlike things
    [InlineData("10 km to km")] // the same unit
    [InlineData("10 furlongs to miles")] // a unit we don't know
    [InlineData("hello world")]
    [InlineData("10 to miles")] // no starting unit
    public void Not_a_conversion(string said) => Assert.Null(Units.Read(said));

    [Fact] public void Shown_keeps_the_words_used()
    {
        var r = Units.Read("10 km to miles");
        Assert.Equal("10 km = 6.213712 miles", r!.Value.Shown);
    }

    [Theory]
    [InlineData("what is 10 km to miles", 6.2137119223733)]
    [InlineData("37 celsius to fahrenheit", 98.6)]
    public void Fast_path_answers_conversions(string said, double want) => Assert.Equal(want, Sums.Read(said)!.Value.Value, 9);

    [Fact] public void Sums_still_work() => Assert.Equal(14, Sums.Read("2 + 3 * 4")!.Value.Value, 9);
}
