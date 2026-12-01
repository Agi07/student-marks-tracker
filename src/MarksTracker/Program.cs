using System.Globalization;
using MarksTracker;

// Use the same number format on every computer, so 70.5 never turns into 70,5.
CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;

Console.WriteLine("=== Student Marks Tracker ===");
Console.WriteLine();

Console.WriteLine("Mark -> Outcome");
foreach (var mark in new[] { 0m, 49.9m, 50m, 74.9m, 75m, 100m })
{
    Console.WriteLine($"{mark,6} -> {Grading.GetOutcome(mark)}");
}

Console.WriteLine();
Console.WriteLine("Valid mark checks");
Console.WriteLine($"IsValidMark(100):   {Grading.IsValidMark(100m)}");
Console.WriteLine($"IsValidMark(100.1): {Grading.IsValidMark(100.1m)}");
Console.WriteLine($"IsValidMark(-1):    {Grading.IsValidMark(-1m)}");

Console.WriteLine();
var results = new[]
{
    new AssessmentResult("Test 1", 70m, 20m),
    new AssessmentResult("Assignment", 55m, 30m),
    new AssessmentResult("Exam", 80m, 50m),
};
var average = Grading.WeightedAverage(results);
Console.WriteLine($"Weighted average: {average}% ({Grading.GetOutcome(average ?? 0m)})");