using System.Globalization;
using FM.UI;

namespace FootballManager.Plugin.Data;

internal static class MoneyDisplay
{
    internal static Dictionary<long, string> Format(string? amounts)
    {
        var parts = amounts?.Split(',') ?? [];
        if (parts.Length is 0 or > 32)
        {
            throw new ArgumentException("Supply 1 to 32 comma-separated GBP amounts.");
        }

        var values = parts.Select(part => long.TryParse(part, NumberStyles.AllowLeadingSign,
            CultureInfo.InvariantCulture, out var value)
                ? value
                : throw new ArgumentException("Amounts must be whole GBP values."));

        return values.Distinct().ToDictionary(value => value,
            value => ChartCurrencyVisualFunctionLibrary.TranslateCurrencyValue(value));
    }
}
