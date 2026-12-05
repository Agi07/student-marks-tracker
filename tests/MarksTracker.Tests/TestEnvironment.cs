using System;
using System.IO;
using System.Linq;
using Microsoft.Data.Sqlite;
using Xunit;
using MarksTracker;

namespace MarksTracker.Tests;

/// <summary>
/// Gives every test its own empty database in its own temporary folder,
/// and removes it afterwards. Real data is never touched.
/// </summary>
public abstract class DatabaseTest : IDisposable
{
    private readonly string _folder;

    protected Database Database { get; }
    protected Repository Repository { get; }
    protected MarksService Service { get; }
    protected ReportService Reports { get; }
    protected ExportService Exporter { get; }
    protected string ExportFolder { get; }

    protected DatabaseTest()
    {
        _folder = Path.Combine(Path.GetTempPath(), "MarksTrackerTests_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_folder);
        ExportFolder = Path.Combine(_folder, "exports");

        Database = new Database(Path.Combine(_folder, "test.db"));
        Database.Initialise();
        Repository = new Repository(Database);
        Service = new MarksService(Repository);
        Reports = new ReportService(Repository);
        Exporter = new ExportService(Repository, ExportFolder);
    }

    public void Dispose()
    {
        // Let go of the database file first, or Windows will refuse to delete it.
        SqliteConnection.ClearAllPools();
        try
        {
            Directory.Delete(_folder, recursive: true);
        }
        catch (IOException)
        {
            // A leftover temp folder is harmless.
        }
        catch (UnauthorizedAccessException)
        {
        }
    }

    /// <summary>One module (PRG101), three assessments (20 + 30 + 50) and one student.</summary>
    protected void SetUpModuleAndStudent()
    {
        Assert.True(Service.RegisterModule("PRG101", "Programming 1").Success);
        Assert.True(Service.AddAssessment("PRG101", "Test 1", "20").Success);
        Assert.True(Service.AddAssessment("PRG101", "Assignment", "30").Success);
        Assert.True(Service.AddAssessment("PRG101", "Exam", "50").Success);
        Assert.True(Service.RegisterStudent("100000001", "Thandi Nkosi").Success);
    }
}
