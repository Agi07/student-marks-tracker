using static MarksTracker.TextFormat;

namespace MarksTracker;

/// <summary>The interactive menu. Input and output are passed in, so it can be tested.</summary>
public sealed class ConsoleApp
{
    private readonly MarksService _service;
    private readonly ReportService _reports;
    private readonly ExportService _exporter;
    private readonly Repository _repository;
    private readonly TextReader _input;
    private readonly TextWriter _output;

    public ConsoleApp(
        MarksService service,
        ReportService reports,
        ExportService exporter,
        Repository repository,
        TextReader input,
        TextWriter output)
    {
        _service = service;
        _reports = reports;
        _exporter = exporter;
        _repository = repository;
        _input = input;
        _output = output;
    }

    public void Run()
    {
        _output.WriteLine("=== Student Marks Tracker ===");

        while (true)
        {
            ShowMenu();
            var choice = Ask("Choose an option");
            if (choice is null) return; // the input has ended

            switch (choice.Trim())
            {
                case "1": AddStudent(); break;
                case "2": AddModule(); break;
                case "3": AddAssessment(); break;
                case "4": RecordMark(); break;
                case "5": Print(_reports.StudentReport(Ask("Student number"))); break;
                case "6": Print(_reports.ModuleReport(Ask("Module code"))); break;
                case "7": Print(_exporter.ExportModule(Ask("Module code"))); break;
                case "8": ListEverything(); break;
                case "9":
                    _output.WriteLine("Goodbye.");
                    return;
                default:
                    _output.WriteLine("Please enter a number from 1 to 9.");
                    break;
            }
        }
    }

    private void ShowMenu()
    {
        _output.WriteLine();
        _output.WriteLine("1. Add a student");
        _output.WriteLine("2. Add a module");
        _output.WriteLine("3. Add an assessment to a module");
        _output.WriteLine("4. Record a mark");
        _output.WriteLine("5. Student report");
        _output.WriteLine("6. Module report");
        _output.WriteLine("7. Export a module to CSV");
        _output.WriteLine("8. List students and modules");
        _output.WriteLine("9. Quit");
    }

    private string? Ask(string prompt)
    {
        _output.Write($"{prompt}: ");
        return _input.ReadLine();
    }

    private void Print(Result result)
    {
        _output.WriteLine();
        _output.WriteLine(result.Success ? result.Message : $"Not done: {result.Message}");
    }

    private void AddStudent()
    {
        var number = Ask("Student number");
        var name = Ask("Full name");
        Print(_service.RegisterStudent(number, name));
    }

    private void AddModule()
    {
        var code = Ask("Module code");
        var name = Ask("Module name");
        Print(_service.RegisterModule(code, name));
    }

    private void AddAssessment()
    {
        var code = Ask("Module code");
        var name = Ask("Assessment name");
        var weight = Ask("Weight (% of the module)");
        Print(_service.AddAssessment(code, name, weight));
    }

    private void RecordMark()
    {
        var number = Ask("Student number");
        var code = Ask("Module code");
        var assessment = Ask("Assessment name");
        var mark = Ask("Mark (0 to 100)");
        Print(_service.RecordMark(number, code, assessment, mark));
    }

    private void ListEverything()
    {
        var modules = _repository.GetModules();
        _output.WriteLine();
        _output.WriteLine($"Modules ({modules.Count})");
        foreach (var module in modules)
        {
            var assessments = _repository.GetAssessments(module.Id);
            var detail = assessments.Count == 0
                ? "no assessments yet"
                : string.Join(", ", assessments.Select(a => $"{a.Name} ({Format(a.Weight)}%)"));
            _output.WriteLine($"  {module.Code}  {module.Name}: {detail}");
        }

        var students = _repository.GetStudents();
        _output.WriteLine($"Students ({students.Count})");
        foreach (var student in students)
        {
            _output.WriteLine($"  {student.StudentNumber}  {student.FullName}");
        }
    }
}