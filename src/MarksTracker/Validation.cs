using System.Globalization;
using System.Text.RegularExpressions;

namespace MarksTracker;

/// <summary>Input rules. Each Check method returns an error message, or null when the input is fine.</summary>
public static class Validation
{
    // \A and \z mean "the very start" and "the very end". Plain ^ and $ would let a
    // trailing line break slip through, so we avoid them on purpose.
    private static readonly Regex NumberPattern = new(@"\A[0-9]{1,3}(\.[0-9]{1,2})?\z");
    private static readonly Regex StudentNumberPattern = new(@"\A[0-9]{5,12}\z");
    private static readonly Regex ModuleCodePattern = new(@"\A[A-Za-z0-9]{3,10}\z");

    /// <summary>Accepts 70, 70.5, 70,5 and 70.55. Rejects everything else, such as 1e3, -5 and 66.666.</summary>
    public static bool TryParseNumber(string? text, out decimal value)
    {
        value = 0m;
        if (text is null) return false;

        var cleaned = text.Trim().Replace(',', '.');
        if (!NumberPattern.IsMatch(cleaned)) return false;

        return decimal.TryParse(
            cleaned, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out value);
    }

    public static string? CheckStudentNumber(string? value) =>
        value is not null && StudentNumberPattern.IsMatch(value)
            ? null
            : "Student number must be 5 to 12 digits.";

    public static string? CheckModuleCode(string? value) =>
        value is not null && ModuleCodePattern.IsMatch(value)
            ? null
            : "Module code must be 3 to 10 letters or digits.";

    public static string? CheckPersonName(string? name)
    {
        if (name is null || name.Length < 2 || name.Length > 100)
        {
            return "Name must be 2 to 100 characters.";
        }

        foreach (var ch in name)
        {
            var allowed = char.IsLetter(ch) || ch == ' ' || ch == '-'
                          || ch == '\'' || ch == '\u2019' || ch == '.';
            if (!allowed)
            {
                return "Name can only contain letters, spaces, hyphens, apostrophes and full stops.";
            }
        }
        return null;
    }

    public static string? CheckLabel(string? text, string what, int maxLength)
    {
        var valid = !string.IsNullOrWhiteSpace(text)
                    && text.Length <= maxLength
                    && !text.Any(char.IsControl);

        return valid
            ? null
            : $"{what} must be 1 to {maxLength} characters with no line breaks or control characters.";
    }
}