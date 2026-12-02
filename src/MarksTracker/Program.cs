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
var reports = new ReportService(repository);

// Quietly set up the data. If a step is refused, stop and say why.
void Do(Result result)
{
    if (!result.Success) throw new InvalidOperationException(result.Message);
}

void Show(string title, Result result)
{
    Console.WriteLine($"##### {title}");
    Console.WriteLine(result.Message);
    Console.WriteLine();
}

Do(service.RegisterModule("PRG101", "Programming 1"));
Do(service.RegisterModule("DBS201", "Databases 2"));
Do(service.AddAssessment("PRG101", "Test 1", "20"));
Do(service.AddAssessment("PRG101", "Assignment", "30"));
Do(service.AddAssessment("PRG101", "Exam", "50"));

Do(service.RegisterStudent("100000001", "Thandi Nkosi"));
Do(service.RegisterStudent("100000002", "Sipho Dlamini"));
Do(service.RegisterStudent("100000003", "Lerato Mokoena"));
Do(service.RegisterStudent("100000004", "Nomsa Zulu"));

Do(service.RecordMark("100000001", "PRG101", "Test 1", "75"));
Do(service.RecordMark("100000001", "PRG101", "Assignment", "55.5"));
Do(service.RecordMark("100000001", "PRG101", "Exam", "80"));

Do(service.RecordMark("100000002", "PRG101", "Test 1", "40"));
Do(service.RecordMark("100000002", "PRG101", "Assignment", "50"));
Do(service.RecordMark("100000002", "PRG101", "Exam", "45"));

Do(service.RecordMark("100000003", "PRG101", "Test 1", "90"));
Do(service.RecordMark("100000003", "PRG101", "Assignment", "85"));

Show("Student with a full set of marks", reports.StudentReport("100000001"));
Show("Student with only some marks", reports.StudentReport("100000003"));
Show("Student with no marks", reports.StudentReport("100000004"));
Show("Module report", reports.ModuleReport("PRG101"));
Show("Module with no marks yet", reports.ModuleReport("DBS201"));
Show("Unknown module", reports.ModuleReport("XYZ999"));
Show("Unknown student", reports.StudentReport("999999999"));