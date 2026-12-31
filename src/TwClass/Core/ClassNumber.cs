using System.Globalization;

namespace TwClass.Core;

/// <summary>
/// The numbers that classes take without brackets. As in Tailwind, there is one way to write each number: w-02 and w-1.50
/// are not classes. What is in brackets is CSS, which has other rules.
/// </summary>
internal static class ClassNumber
{
    /// <summary>
    /// Parses a whole number that is not negative, such as the 45 of rotate-45.
    /// </summary>
    public static bool TryParseWhole(string text, out int number)
    {
        number = default;
        return HasNoExtraZero(text) && int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out number);
    }

    /// <summary>
    /// Parses a whole number of any size, for properties that are not whole numbers in Avalonia.
    /// </summary>
    public static bool TryParseWhole(string text, out double number)
    {
        number = default;

        // Very long numbers become infinity, which Avalonia rejects for most properties.
        return HasNoExtraZero(text) &&
            double.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out number) &&
            double.IsFinite(number);
    }

    /// <summary>
    /// Parses a number in steps of a quarter, such as the 2.5 of p-2.5 and bg-sky-500/2.5.
    /// </summary>
    public static bool TryParseQuarters(string text, out double number)
    {
        number = default;
        return HasNoExtraZero(text) &&
            double.TryParse(text, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out number) &&
            double.IsFinite(number) &&
            number * 4 == Math.Floor(number * 4);
    }

    private static bool HasNoExtraZero(string text) =>
        text.Length > 0 && text[0] is >= '0' and <= '9' && text[^1] is >= '0' and <= '9' &&
        (text is "0" || text[0] != '0' || text[1] == '.') &&
        (text[^1] != '0' || text.IndexOf('.') < 0);
}
