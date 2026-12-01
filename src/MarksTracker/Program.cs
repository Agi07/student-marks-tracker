using System.Globalization;
using MarksTracker;

// Use the same number format on every computer, so 70.5 never turns into 70,5.
CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;

// A throw-away database in the temp folder, rebuilt from scratch on every run.
var databaseFile = Path.Combine(Path.GetTempPath(), "marks_tracker_demo.db");
if (File.Exists(databaseFile)) File.Delete(databaseFile);

var database = new Database(databaseFile);
database.Initialise();
var repository = new Repository(database);
var service = new MarksService(repository);

void Show(string label, Result result)
{
    var status = result.Success ? "OK" : "REFUSED";
    Console.WriteLine($"  {label} -> {status}: {result.Message}");
}

void ShowAverage()
{
    var student = repository.FindStudentByNumber("100000001")!;
    var module = repository.FindModuleByCode("PRG101")!;
    var average = Grading.WeightedAverage(repository.GetResults(student.Id, module.Id));
    Console.WriteLine($"  Weighted average: {average}% ({Grading.GetOutcome(average ?? 0m)})");
}

Console.WriteLine("Setting up");
Show("Student 100000001 Thandi Nkosi", service.RegisterStudent("100000001", "Thandi Nkosi"));
Show("Module prg101 Programming 1", service.RegisterModule("prg101", "Programming 1"));
Show("Test 1 (20)", service.AddAssessment("PRG101", "Test 1", "20"));
Show("Assignment (30)", service.AddAssessment("PRG101", "Assignment", "30"));
Show("Exam (50)", service.AddAssessment("PRG101", "Exam", "50"));
Show("Extra (5)", service.AddAssessment("PRG101", "Extra", "5"));

Console.WriteLine();
Console.WriteLine("Recording marks");
Show("Test 1 = 70", service.RecordMark("100000001", "PRG101", "Test 1", "70"));
Show("assignment = 55,5", service.RecordMark("100000001", "PRG101", "assignment", "55,5"));
Show("Exam = 80", service.RecordMark("100000001", "PRG101", "Exam", "80"));
ShowAverage();

Console.WriteLine();
Console.WriteLine("Changing a mark");
Show("Test 1 = 75", service.RecordMark("100000001", "PRG101", "Test 1", "75"));
ShowAverage();

Console.WriteLine();
Console.WriteLine("Refusing bad input");
Show("Test 1 = 101", service.RecordMark("100000001", "PRG101", "Test 1", "101"));
Show("Test 1 = abc", service.RecordMark("100000001", "PRG101", "Test 1", "abc"));
Show("Test 1 = 66.666", service.RecordMark("100000001", "PRG101", "Test 1", "66.666"));
Show("Test 1 = -5", service.RecordMark("100000001", "PRG101", "Test 1", "-5"));
Show("Student 999999999", service.RecordMark("999999999", "PRG101", "Test 1", "50"));
Show("Quiz = 50", service.RecordMark("100000001", "PRG101", "Quiz", "50"));
Show("Student number 12ab", service.RegisterStudent("12ab", "Sipho Dlamini"));
Show("Name <script>", service.RegisterStudent("100000002", "Sipho <script>"));
Show("Name with SQL", service.RegisterStudent("100000002", "Robert'); DROP TABLE students;--"));
Show("Duplicate number", service.RegisterStudent("100000001", "Someone Else"));
Show("Name O'Brien-Dlamini", service.RegisterStudent("100000002", "Sipho O'Brien-Dlamini"));