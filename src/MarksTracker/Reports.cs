using System.Text;
using static MarksTracker.TextFormat;

namespace MarksTracker;

public record ModuleStatistics(
    int StudentCount,
    decimal Average,
    decimal Highest,
    decimal Lowest,
    int PassCount,
    decimal PassRate);

public static class Statistics
{
    /// <summary>Class statistics from each student's average. Returns null when there are none.</summary>
    public static ModuleStatistics? Calculate(IReadOnlyCollection<decimal> averages)
    {
        if (averages.Count == 0) return null; // avoids dividing by zero

        var average = Grading.Round(averages.Sum() / averages.Count);
        var passCount = averages.Count(a => Grading.GetOutcome(a) != Outcome.Fail);
        var passRate = Grading.Round(passCount * 100m / averages.Count);

        return new ModuleStatistics(
            averages.Count, average, averages.Max(), averages.Min(), passCount, passRate);
    }
}

/// <summary>Builds the printable reports.</summary>
public sealed class ReportService
{
    private readonly Repository _repository;

    public ReportService(Repository repository) => _repository = repository;

    public Result StudentReport(string? studentNumber)
    {
        var number = studentNumber?.Trim() ?? "";
        var student = _repository.FindStudentByNumber(number);
        if (student is null) return Result.Fail($"No student with number {Safe(number)}.");

        var text = new StringBuilder();
        text.AppendLine($"Student report: {student.FullName} ({student.StudentNumber})");

        var modules = _repository.GetModulesWithMarks(student.Id);
        if (modules.Count == 0)
        {
            text.AppendLine();
            text.AppendLine("No marks recorded yet.");
            return Result.Ok(text.ToString().TrimEnd());
        }

        foreach (var module in modules)
        {
            var results = _repository.GetResults(student.Id, module.Id);

            text.AppendLine();
            text.AppendLine($"{module.Code}  {module.Name}");
            foreach (var result in results)
            {
                text.AppendLine(
                    $"  {Fit(result.Name, 16),-16}{Format(result.Mark),6}   weight {Format(result.Weight)}");
            }

            var average = Grading.WeightedAverage(results) ?? 0m;
            var done = results.Sum(r => r.Weight);
            text.AppendLine(
                $"  Average so far: {FormatAverage(average)}% ({Grading.GetOutcome(average)}), " +
                $"based on {Format(done)}% of the module");
        }

        return Result.Ok(text.ToString().TrimEnd());
    }

    public Result ModuleReport(string? moduleCode)
    {
        var code = (moduleCode?.Trim() ?? "").ToUpperInvariant();
        var module = _repository.FindModuleByCode(code);
        if (module is null) return Result.Fail($"No module with code {Safe(code)}.");

        var assessments = _repository.GetAssessments(module.Id);

        var text = new StringBuilder();
        text.AppendLine($"Module report: {module.Code}  {module.Name}");
        text.AppendLine();
        text.AppendLine(assessments.Count == 0
            ? "Assessments: none yet"
            : "Assessments: " + string.Join(", ", assessments.Select(a => $"{a.Name} ({Format(a.Weight)})")));
        text.AppendLine($"Total weight: {Format(_repository.TotalWeight(module.Id))}");

        var rows = _repository.GetStudentsWithMarks(module.Id)
            .Select(student =>
            {
                var results = _repository.GetResults(student.Id, module.Id);
                return new
                {
                    Student = student,
                    Average = Grading.WeightedAverage(results) ?? 0m,
                    Done = results.Sum(r => r.Weight),
                };
            })
            .OrderByDescending(row => row.Average)
            .ThenBy(row => row.Student.StudentNumber, StringComparer.Ordinal)
            .ToList();

        if (rows.Count == 0)
        {
            text.AppendLine();
            text.AppendLine("No marks recorded yet.");
            return Result.Ok(text.ToString().TrimEnd());
        }

        text.AppendLine();
        text.AppendLine($"{"Student",-32}{"Average",8}{"Done",7}  Outcome");
        foreach (var row in rows)
        {
            var label = Fit($"{row.Student.StudentNumber} {row.Student.FullName}", 32);
            text.AppendLine(
                $"{label,-32}{FormatAverage(row.Average) + "%",8}{Format(row.Done) + "%",7}  " +
                $"{Grading.GetOutcome(row.Average)}");
        }

        var stats = Statistics.Calculate(rows.Select(row => row.Average).ToList())!;
        text.AppendLine();
        text.AppendLine(
            $"Class statistics ({stats.StudentCount} student{(stats.StudentCount == 1 ? "" : "s")})");
        text.AppendLine($"  Average:   {FormatAverage(stats.Average)}%");
        text.AppendLine($"  Highest:   {FormatAverage(stats.Highest)}%");
        text.AppendLine($"  Lowest:    {FormatAverage(stats.Lowest)}%");
        text.AppendLine(
            $"  Pass rate: {FormatAverage(stats.PassRate)}% ({stats.PassCount} of {stats.StudentCount})");
        text.AppendLine("  (averages are based on the marks entered so far)");

        return Result.Ok(text.ToString().TrimEnd());
    }
}