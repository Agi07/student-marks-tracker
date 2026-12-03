using System.Globalization;
using System.Text;
using MarksTracker;

// Use the same number format on every computer, so 70.5 never turns into 70,5.
CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;

// UTF-8 lets names with accents (like Zoë) show correctly in the console.
try
{
    Console.OutputEncoding = Encoding.UTF8;
    Console.InputEncoding = Encoding.UTF8;
}
catch (IOException)
{
    // Not every console allows changing the encoding. The app still works.
}

// --demo uses a throw-away database filled with sample data.
var demo = args.Contains("--demo");

var dataFolder = demo
    ? Path.Combine(Path.GetTempPath(), "MarksTrackerDemo")
    : Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "StudentMarksTracker");
Directory.CreateDirectory(dataFolder);

var databaseFile = Path.Combine(dataFolder, "marks.db");
if (demo && File.Exists(databaseFile)) File.Delete(databaseFile);

var database = new Database(databaseFile);
database.Initialise();

var repository = new Repository(database);
var service = new MarksService(repository);
var reports = new ReportService(repository);
var exporter = new ExportService(repository, Path.Combine(dataFolder, "exports"));

if (demo) DemoData.Load(service);

Console.WriteLine(demo
    ? "DEMO MODE: sample data, thrown away every time."
    : $"Your data is saved in {dataFolder}");

new ConsoleApp(service, reports, exporter, repository, Console.In, Console.Out).Run();