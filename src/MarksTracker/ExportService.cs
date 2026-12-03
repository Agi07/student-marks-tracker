using System.Text;
using static MarksTracker.TextFormat;

namespace MarksTracker;

public static class Csv
{
    /// <summary>
    /// Make one CSV cell safe.
    /// Spreadsheets run text starting with = + - @ as a formula (CSV injection),
    /// so those get a leading apostrophe. Cells with commas, quotes or line breaks
    /// are wrapped in quotes, with any quotes inside doubled.
    /// </summary>
    public static string Cell(string value)
    {
        var text = value;
        if (text.Length > 0 && "=+-@\t\r".Contains(text[0]))
        {
            text = "'" + text;
        }
        if (text.IndexOfAny(new[] { ',', '"', '\r', '\n' }) >= 0)
        {
            text = "\"" + text.Replace("\"", "\"\"") + "\"";
        }
        return text;
    }

    public static string Row(IEnumerable<string> cells) => string.Join(",", cells.Select(Cell));
}

/// <summary>Writes a module's marks to a CSV file that opens in Excel.</summary>
public sealed class ExportService
{
    private readonly Repository _repository;
    private readonly string _exportFolder;

    public ExportService(Repository repository, string exportFolder)
    {
        _repository = repository;
        _exportFolder = exportFolder;
    }

    public Result ExportModule(string? moduleCode)
    {
        var code = (moduleCode?.Trim() ?? "").ToUpperInvariant();
        var module = _repository.FindModuleByCode(code);
        if (module is null) return Result.Fail($"No module with code {Safe(code)}.");

        var students = _repository.GetStudentsWithMarks(module.Id);
        if (students.Count == 0)
        {
            return Result.Fail($"Nothing to export yet: {module.Code} has no marks.");
        }

        try
        {
            Directory.CreateDirectory(_exportFolder);

            // The program chooses the file name. The module code was validated as
            // letters and digits only, so it cannot contain a path.
            var path = Path.Combine(_exportFolder, $"{module.Code}_marks.csv");

            // The byte order mark lets Excel read accented letters correctly.
            File.WriteAllText(path, BuildModuleCsv(module), new UTF8Encoding(true));
            return Result.Ok($"Exported {students.Count} student(s) to {path}");
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            return Result.Fail($"Could not write the file: {error.Message}");
        }
    }

    /// <summary>The CSV text for a module: one row per student, one column per assessment.</summary>
    public string BuildModuleCsv(Module module)
    {
        var assessments = _repository.GetAssessments(module.Id);

        var header = new List<string> { "Student number", "Student name" };
        header.AddRange(assessments.Select(a => $"{a.Name} ({Format(a.Weight)}%)"));
        header.Add("Average (%)");
        header.Add("Outcome");

        var lines = new List<string> { Csv.Row(header) };

        foreach (var student in _repository.GetStudentsWithMarks(module.Id))
        {
            var results = _repository.GetResults(student.Id, module.Id);
            var markByName = results.ToDictionary(r => r.Name);
            var average = Grading.WeightedAverage(results) ?? 0m;

            var cells = new List<string> { student.StudentNumber, student.FullName };
            cells.AddRange(assessments.Select(a =>
                markByName.TryGetValue(a.Name, out var result) ? Format(result.Mark) : ""));
            cells.Add(FormatAverage(average));
            cells.Add(Grading.GetOutcome(average).ToString());
            lines.Add(Csv.Row(cells));
        }

        return string.Join("\r\n", lines) + "\r\n";
    }
}