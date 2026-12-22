using System.Globalization;
using System.Text.RegularExpressions;

namespace Itachi.Core.Mind;

/// <summary>
/// Unit conversions, worked out from fixed tables instead of guessed by a model. "10 km to miles", "37°C to
/// Fahrenheit", "1 GB in MB", "2 hours in seconds". A conversion between unlike things, or between a unit and
/// itself, is not a conversion and returns null.
/// </summary>
public static partial class Units
{
    [GeneratedRegex(@"^(?:convert|change|please)?\s*(?<n>\d+(?:\.\d+)?)\s*(?<from>[a-z°]+(?:/[a-z°]+)?(?:\s[a-z]+)?)\s*(?:to|into|in|me|mein|ko|में|को)\s+(?<to>[a-z°]+(?:/[a-z°]+)?(?:\s[a-z]+)?)\s*(?:please)?[?.!।]*$", RegexOptions.IgnoreCase)]
    private static partial Regex Pattern();

    /// <summary>(dimension, how many base units one of these is). Base: metre, gram, second, byte, litre, joule.</summary>
    static readonly Dictionary<string, (string Dim, double Factor)> Table = new(StringComparer.OrdinalIgnoreCase)
    {
        // Length, in metres.
        ["mm"] = ("length", 0.001), ["millimetre"] = ("length", 0.001), ["millimetres"] = ("length", 0.001), ["millimeter"] = ("length", 0.001), ["millimeters"] = ("length", 0.001),
        ["cm"] = ("length", 0.01), ["centimetre"] = ("length", 0.01), ["centimetres"] = ("length", 0.01), ["centimeter"] = ("length", 0.01), ["centimeters"] = ("length", 0.01),
        ["m"] = ("length", 1), ["metre"] = ("length", 1), ["metres"] = ("length", 1), ["meter"] = ("length", 1), ["meters"] = ("length", 1),
        ["km"] = ("length", 1000), ["kilometre"] = ("length", 1000), ["kilometres"] = ("length", 1000), ["kilometer"] = ("length", 1000), ["kilometers"] = ("length", 1000),
        ["in"] = ("length", 0.0254), ["inch"] = ("length", 0.0254), ["inches"] = ("length", 0.0254),
        ["ft"] = ("length", 0.3048), ["foot"] = ("length", 0.3048), ["feet"] = ("length", 0.3048),
        ["yd"] = ("length", 0.9144), ["yard"] = ("length", 0.9144), ["yards"] = ("length", 0.9144),
        ["mi"] = ("length", 1609.344), ["mile"] = ("length", 1609.344), ["miles"] = ("length", 1609.344),
        ["nmi"] = ("length", 1852), ["nautical mile"] = ("length", 1852), ["nautical miles"] = ("length", 1852),
        // Mass, in grams.
        ["mg"] = ("mass", 0.001), ["milligram"] = ("mass", 0.001), ["milligrams"] = ("mass", 0.001),
        ["g"] = ("mass", 1), ["gram"] = ("mass", 1), ["grams"] = ("mass", 1),
        ["kg"] = ("mass", 1000), ["kilogram"] = ("mass", 1000), ["kilograms"] = ("mass", 1000),
        ["quintal"] = ("mass", 100_000), ["quintals"] = ("mass", 100_000),
        ["t"] = ("mass", 1_000_000), ["tonne"] = ("mass", 1_000_000), ["tonnes"] = ("mass", 1_000_000), ["ton"] = ("mass", 1_000_000), ["tons"] = ("mass", 1_000_000),
        ["oz"] = ("mass", 28.349523125), ["ounce"] = ("mass", 28.349523125), ["ounces"] = ("mass", 28.349523125),
        ["lb"] = ("mass", 453.59237), ["lbs"] = ("mass", 453.59237), ["pound"] = ("mass", 453.59237), ["pounds"] = ("mass", 453.59237),
        ["stone"] = ("mass", 6350.29318), ["stones"] = ("mass", 6350.29318),
        // Time, in seconds.
        ["ms"] = ("time", 0.001), ["millisecond"] = ("time", 0.001), ["milliseconds"] = ("time", 0.001),
        ["s"] = ("time", 1), ["sec"] = ("time", 1), ["secs"] = ("time", 1), ["second"] = ("time", 1), ["seconds"] = ("time", 1),
        ["min"] = ("time", 60), ["minute"] = ("time", 60), ["minutes"] = ("time", 60),
        ["hr"] = ("time", 3600), ["hour"] = ("time", 3600), ["hours"] = ("time", 3600),
        ["day"] = ("time", 86_400), ["days"] = ("time", 86_400),
        ["week"] = ("time", 604_800), ["weeks"] = ("time", 604_800),
        ["fortnight"] = ("time", 1_209_600), ["fortnights"] = ("time", 1_209_600),
        // Data, in bytes. KB means 1024, as it does in almost every tool people actually use.
        ["b"] = ("data", 1), ["byte"] = ("data", 1), ["bytes"] = ("data", 1),
        ["kb"] = ("data", 1024), ["kib"] = ("data", 1024), ["kilobyte"] = ("data", 1024), ["kilobytes"] = ("data", 1024),
        ["mb"] = ("data", 1024d * 1024), ["mib"] = ("data", 1024d * 1024), ["megabyte"] = ("data", 1024d * 1024), ["megabytes"] = ("data", 1024d * 1024),
        ["gb"] = ("data", 1024d * 1024 * 1024), ["gib"] = ("data", 1024d * 1024 * 1024), ["gigabyte"] = ("data", 1024d * 1024 * 1024), ["gigabytes"] = ("data", 1024d * 1024 * 1024),
        ["tb"] = ("data", 1024d * 1024 * 1024 * 1024), ["tib"] = ("data", 1024d * 1024 * 1024 * 1024), ["terabyte"] = ("data", 1024d * 1024 * 1024 * 1024), ["terabytes"] = ("data", 1024d * 1024 * 1024 * 1024),
        ["pb"] = ("data", 1024d * 1024 * 1024 * 1024 * 1024), ["pib"] = ("data", 1024d * 1024 * 1024 * 1024 * 1024), ["petabyte"] = ("data", 1024d * 1024 * 1024 * 1024 * 1024), ["petabytes"] = ("data", 1024d * 1024 * 1024 * 1024 * 1024),
        // Volume, in litres.
        ["ml"] = ("volume", 0.001), ["millilitre"] = ("volume", 0.001), ["millilitres"] = ("volume", 0.001), ["milliliter"] = ("volume", 0.001), ["milliliters"] = ("volume", 0.001),
        ["l"] = ("volume", 1), ["litre"] = ("volume", 1), ["litres"] = ("volume", 1), ["liter"] = ("volume", 1), ["liters"] = ("volume", 1),
        ["kl"] = ("volume", 1000), ["kilolitre"] = ("volume", 1000), ["kilolitres"] = ("volume", 1000), ["kiloliter"] = ("volume", 1000), ["kiloliters"] = ("volume", 1000),
        ["cup"] = ("volume", 0.2365882365), ["cups"] = ("volume", 0.2365882365),
        ["pint"] = ("volume", 0.473176473), ["pints"] = ("volume", 0.473176473),
        ["quart"] = ("volume", 0.946352946), ["quarts"] = ("volume", 0.946352946),
        ["gal"] = ("volume", 3.785411784), ["gallon"] = ("volume", 3.785411784), ["gallons"] = ("volume", 3.785411784),
        // Energy, in joules.
        ["j"] = ("energy", 1), ["joule"] = ("energy", 1), ["joules"] = ("energy", 1),
        ["kj"] = ("energy", 1000), ["kilojoule"] = ("energy", 1000), ["kilojoules"] = ("energy", 1000),
        ["cal"] = ("energy", 4.184), ["calorie"] = ("energy", 4.184), ["calories"] = ("energy", 4.184),
        ["kcal"] = ("energy", 4184), ["kilocalorie"] = ("energy", 4184), ["kilocalories"] = ("energy", 4184),
        ["kwh"] = ("energy", 3_600_000), ["kilowatt hour"] = ("energy", 3_600_000), ["kilowatt hours"] = ("energy", 3_600_000),
        // Speed, in metres per second.
        ["mph"] = ("speed", 0.44704), ["miles per hour"] = ("speed", 0.44704), ["mile per hour"] = ("speed", 0.44704),
        ["kph"] = ("speed", 1.0 / 3.6), ["km/h"] = ("speed", 1.0 / 3.6), ["kilometers per hour"] = ("speed", 1.0 / 3.6), ["kilometres per hour"] = ("speed", 1.0 / 3.6),
        ["m/s"] = ("speed", 1), ["mps"] = ("speed", 1), ["metres per second"] = ("speed", 1), ["meters per second"] = ("speed", 1),
        ["knot"] = ("speed", 0.514444), ["knots"] = ("speed", 0.514444),
        ["ft/s"] = ("speed", 0.3048), ["feet per second"] = ("speed", 0.3048), ["foot per second"] = ("speed", 0.3048),
        // Area, in square metres.
        ["sq m"] = ("area", 1), ["sqm"] = ("area", 1), ["square metre"] = ("area", 1), ["square metres"] = ("area", 1), ["square meter"] = ("area", 1), ["square meters"] = ("area", 1),
        ["sq ft"] = ("area", 0.09290304), ["sqft"] = ("area", 0.09290304), ["square foot"] = ("area", 0.09290304), ["square feet"] = ("area", 0.09290304),
        ["sq yd"] = ("area", 0.83612736), ["square yard"] = ("area", 0.83612736), ["square yards"] = ("area", 0.83612736),
        ["acre"] = ("area", 4046.8564224), ["acres"] = ("area", 4046.8564224),
        ["hectare"] = ("area", 10000), ["hectares"] = ("area", 10000),
        ["sq km"] = ("area", 1_000_000),
        // Counts, in single things.
        ["unit"] = ("count", 1), ["units"] = ("count", 1), ["item"] = ("count", 1), ["items"] = ("count", 1),
        ["pair"] = ("count", 2), ["pairs"] = ("count", 2),
        ["dozen"] = ("count", 12), ["dozens"] = ("count", 12),
        ["score"] = ("count", 20), ["scores"] = ("count", 20),
        ["gross"] = ("count", 144),
    };

    static string Key(string s) => Regex.Replace(s.Trim().ToLowerInvariant(), @"\s+", " ").TrimEnd('.').Replace("°", "").Trim();

    static bool Temp(string key, out string scale) => key switch
    {
        "c" or "celsius" or "centigrade" => scale = "C", true,
        "f" or "fahrenheit" => scale = "F", true,
        "k" or "kelvin" => scale = "K", true,
        _ => scale = "", false,
    };

    /// <returns>The conversion as understood and its value, or null when it isn't one.</returns>
    public static (string Shown, double Value)? Read(string text)
    {
        var m = Pattern().Match(text.Trim()); if (!m.Success) return null;
        if (!double.TryParse(m.Groups["n"].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var n) || !double.IsFinite(n)) return null;
        var from = Key(m.Groups["from"].Value), to = Key(m.Groups["to"].Value);
        if (from == to) return null;
        double v;
        if (Temp(from, out var fs) && Temp(to, out var ts))
        {
            var celsius = fs switch { "C" => n, "F" => (n - 32) * 5 / 9, _ => n - 273.15 };
            v = ts switch { "C" => celsius, "F" => celsius * 9 / 5 + 32, _ => celsius + 273.15 };
        }
        else
        {
            if (!Table.TryGetValue(from, out var f) || !Table.TryGetValue(to, out var t) || f.Dim != t.Dim) return null;
            v = n * f.Factor / t.Factor;
        }
        if (!double.IsFinite(v)) return null;
        var shown = $"{m.Groups["n"].Value} {m.Groups["from"].Value.Trim()} = {Format(v)} {m.Groups["to"].Value.Trim()}";
        return (shown, Math.Round(v, 10));
    }

    static string Format(double v) => v.ToString(Math.Abs(v) is >= 1 ? "#,##0.######" : "0.##########", CultureInfo.InvariantCulture);
}
