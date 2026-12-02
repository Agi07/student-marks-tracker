using System.Globalization;

namespace MarksTracker;

/// <summary>Small helpers for showing numbers and typed text.</summary>
public static class TextFormat
{
    /// <summary>70 becomes "70" and 67.5 becomes "67.5", always with a dot.</summary>
    public static string Format(decimal value) =>
        value.ToString("0.##", CultureInfo.InvariantCulture);

    /// <summary>Averages always show one decimal: 70 becomes "70.0".</summary>
    public static string FormatAverage(decimal value) =>
        value.ToString("0.0", CultureInfo.InvariantCulture);

    /// <summary>Shorten text so it fits a column.</summary>
    public static string Fit(string text, int width) =>
        text.Length <= width ? text : text[..(width - 3)] + "...";

    /// <summary>
    /// Make typed text safe to put in a message or log: control characters become "?"
    /// and long text is shortened. Stops fake lines being forged (log injection).
    /// </summary>
    public static string Safe(string text)
    {
        var cleaned = new string(text.Select(ch => char.IsControl(ch) ? '?' : ch).ToArray());
        return cleaned.Length > 40 ? cleaned[..40] + "..." : cleaned;
    }
}