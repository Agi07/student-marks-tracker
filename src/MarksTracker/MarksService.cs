using System.Globalization;

namespace MarksTracker;

public record Result(bool Success, string Message)
{
    public static Result Ok(string message) => new(true, message);
    public static Result Fail(string message) => new(false, message);
}

/// <summary>The business rules. Everything is checked here before it reaches the database.</summary>
public sealed class MarksService
{
    private const string MarkProblem =
        "Mark must be a number from 0 to 100 with at most two decimals.";

    private readonly Repository _repository;

    public MarksService(Repository repository) => _repository = repository;

    public Result RegisterStudent(string? studentNumber, string? fullName)
    {
        var number = studentNumber?.Trim() ?? "";
        var name = NormaliseSpaces(fullName);

        var problem = Validation.CheckStudentNumber(number) ?? Validation.CheckPersonName(name);
        if (problem is not null) return Result.Fail(problem);

        return _repository.AddStudent(number, name)
            ? Result.Ok($"Student {number} added.")
            : Result.Fail($"A student with number {number} already exists.");
    }

    public Result RegisterModule(string? code, string? name)
    {
        var moduleCode = (code?.Trim() ?? "").ToUpperInvariant();
        var moduleName = NormaliseSpaces(name);

        var problem = Validation.CheckModuleCode(moduleCode)
                      ?? Validation.CheckLabel(moduleName, "Module name", 100);
        if (problem is not null) return Result.Fail(problem);

        return _repository.AddModule(moduleCode, moduleName)
            ? Result.Ok($"Module {moduleCode} added.")
            : Result.Fail($"A module with code {moduleCode} already exists.");
    }

    public Result AddAssessment(string? moduleCode, string? assessmentName, string? weightText)
    {
        var code = (moduleCode?.Trim() ?? "").ToUpperInvariant();
        var name = NormaliseSpaces(assessmentName);

        var module = _repository.FindModuleByCode(code);
        if (module is null) return Result.Fail($"No module with code {Safe(code)}.");

        var problem = Validation.CheckLabel(name, "Assessment name", 50);
        if (problem is not null) return Result.Fail(problem);

        if (!Validation.TryParseNumber(weightText, out var weight) || !Grading.IsValidWeight(weight))
        {
            return Result.Fail("Weight must be a number above 0 and up to 100, with at most two decimals.");
        }

        var existing = _repository.GetAssessments(module.Id);
        if (existing.Any(a => string.Equals(a.Name, name, StringComparison.OrdinalIgnoreCase)))
        {
            return Result.Fail($"{module.Code} already has an assessment called {name}.");
        }

        var current = _repository.TotalWeight(module.Id);
        if (current + weight > 100m)
        {
            return Result.Fail(
                $"The weights for {module.Code} would add up to more than 100 (currently {Format(current)}).");
        }

        if (!_repository.AddAssessment(module.Id, name, weight))
        {
            return Result.Fail($"{module.Code} already has an assessment called {name}.");
        }
        return Result.Ok($"Added {name} ({Format(weight)}%) to {module.Code}.");
    }

    public Result RecordMark(
        string? studentNumber, string? moduleCode, string? assessmentName, string? markText)
    {
        var number = studentNumber?.Trim() ?? "";
        var code = (moduleCode?.Trim() ?? "").ToUpperInvariant();
        var name = NormaliseSpaces(assessmentName);

        var student = _repository.FindStudentByNumber(number);
        if (student is null) return Result.Fail($"No student with number {Safe(number)}.");

        var module = _repository.FindModuleByCode(code);
        if (module is null) return Result.Fail($"No module with code {Safe(code)}.");

        var assessment = _repository.GetAssessments(module.Id)
            .FirstOrDefault(a => string.Equals(a.Name, name, StringComparison.OrdinalIgnoreCase));
        if (assessment is null)
        {
            return Result.Fail($"{module.Code} has no assessment called {Safe(name)}.");
        }

        if (!Validation.TryParseNumber(markText, out var mark) || !Grading.IsValidMark(mark))
        {
            return Result.Fail(MarkProblem);
        }

        _repository.SetMark(student.Id, assessment.Id, mark);
        return Result.Ok(
            $"Recorded {Format(mark)} for {student.FullName} in {module.Code} / {assessment.Name}.");
    }

    /// <summary>Collapse repeated spaces and trim the ends.</summary>
    private static string NormaliseSpaces(string? text) =>
        string.Join(' ', (text ?? "").Split(
            ' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));

    /// <summary>Show 70 as "70" and 67.5 as "67.5", always with a dot.</summary>
    private static string Format(decimal value) =>
        value.ToString("0.##", CultureInfo.InvariantCulture);

    /// <summary>
    /// Make typed text safe to put in a message or log: control characters become "?"
    /// and long text is shortened. Stops fake lines being forged (log injection).
    /// </summary>
    private static string Safe(string text)
    {
        var cleaned = new string(text.Select(ch => char.IsControl(ch) ? '?' : ch).ToArray());
        return cleaned.Length > 40 ? cleaned[..40] + "..." : cleaned;
    }
}