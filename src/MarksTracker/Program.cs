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

Console.WriteLine("Adding students");
Console.WriteLine($"  100000001 Thandi Nkosi -> {repository.AddStudent("100000001", "Thandi Nkosi")}");
Console.WriteLine($"  100000002 Sipho Dlamini -> {repository.AddStudent("100000002", "Sipho Dlamini")}");
Console.WriteLine($"  100000001 Someone Else -> {repository.AddStudent("100000001", "Someone Else")}");

Console.WriteLine();
Console.WriteLine("Adding modules");
Console.WriteLine($"  PRG101 Programming 1 -> {repository.AddModule("PRG101", "Programming 1")}");
Console.WriteLine($"  DBS201 Databases 2 -> {repository.AddModule("DBS201", "Databases 2")}");
Console.WriteLine($"  PRG101 Another Name -> {repository.AddModule("PRG101", "Another Name")}");

Console.WriteLine();
Console.WriteLine("Students in the database");
foreach (var student in repository.GetStudents())
{
    Console.WriteLine($"  {student.StudentNumber}  {student.FullName}");
}

Console.WriteLine();
Console.WriteLine("Modules in the database");
foreach (var module in repository.GetModules())
{
    Console.WriteLine($"  {module.Code}  {module.Name}");
}

Console.WriteLine();
Console.WriteLine("Looking up students");
Console.WriteLine($"  100000002 -> {repository.FindStudentByNumber("100000002")?.FullName ?? "(none)"}");
Console.WriteLine($"  999999999 -> {repository.FindStudentByNumber("999999999")?.FullName ?? "(none)"}");

Console.WriteLine();
Console.WriteLine("SQL injection attempts");
foreach (var attack in new[] { "' OR '1'='1", "x'; DROP TABLE students; --" })
{
    Console.WriteLine($"  {attack} -> {repository.FindStudentByNumber(attack)?.FullName ?? "(none)"}");
}
Console.WriteLine($"  Students still in the database: {repository.CountStudents()}");