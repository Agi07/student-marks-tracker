namespace MarksTracker;

public enum Outcome
{
    Fail,
    Pass,
    Distinction,
}

/// <summary>One mark for one assessment, and how much it counts towards the module.</summary>
public record AssessmentResult(string Name, decimal Mark, decimal Weight);

public static class Grading
{
    // These are common South African university rules. Change them to match your institution.
    public const decimal PassMark = 50m;
    public const decimal DistinctionMark = 75m;

    public static bool IsValidMark(decimal mark) => mark >= 0m && mark <= 100m;

    public static bool IsValidWeight(decimal weight) => weight > 0m && weight <= 100m;

    /// <summary>Pass or fail, based on the mark exactly as it is shown to the student.</summary>
    public static Outcome GetOutcome(decimal percentage)
    {
        if (percentage >= DistinctionMark) return Outcome.Distinction;
        if (percentage >= PassMark) return Outcome.Pass;
        return Outcome.Fail;
    }

    /// <summary>
    /// Weighted average of the marks entered so far, rounded to one decimal place.
    /// Returns null when there are no marks yet.
    /// </summary>
    public static decimal? WeightedAverage(IEnumerable<AssessmentResult> results)
    {
        decimal totalWeight = 0m;
        decimal weightedSum = 0m;

        foreach (var result in results)
        {
            totalWeight += result.Weight;
            weightedSum += result.Mark * result.Weight;
        }

        if (totalWeight == 0m) return null;
        return Round(weightedSum / totalWeight);
    }

    /// <summary>
    /// Round half up (49.95 becomes 50.0). The default in C# rounds half to the nearest
    /// even number, which surprises people, so we choose the rule on purpose.
    /// </summary>
    public static decimal Round(decimal value) =>
        Math.Round(value, 1, MidpointRounding.AwayFromZero);
}