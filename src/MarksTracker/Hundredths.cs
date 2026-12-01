namespace MarksTracker;

/// <summary>
/// Marks and weights are stored as whole hundredths, so 67.5 is stored as 6750.
/// SQLite has no exact decimal type, and whole numbers never drift.
/// </summary>
public static class Hundredths
{
    public static int ToStorage(decimal value) =>
        (int)Math.Round(value * 100m, MidpointRounding.AwayFromZero);

    public static decimal FromStorage(int stored) => stored / 100m;
}