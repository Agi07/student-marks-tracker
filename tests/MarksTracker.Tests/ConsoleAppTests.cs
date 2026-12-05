using System;
using System.IO;
using System.Linq;
using Xunit;
using MarksTracker;

namespace MarksTracker.Tests;

public class ConsoleAppTests : DatabaseTest
{
    /// <summary>Types the given lines into the menu, and returns everything it printed.</summary>
    private string RunApp(params string[] lines)
    {
        var input = new StringReader(string.Join("\n", lines) + "\n");
        var output = new StringWriter();
        new ConsoleApp(Service, Reports, Exporter, Repository, input, output).Run();
        return output.ToString();
    }

    [Fact]
    public void Option_9_says_goodbye()
    {
        Assert.Contains("Goodbye.", RunApp("9"));
    }

    [Fact]
    public void Running_out_of_input_ends_the_program_without_a_crash()
    {
        var output = RunApp();

        Assert.Contains("Please enter a number from 1 to 9.", output);
    }

    [Fact]
    public void An_unknown_option_is_explained()
    {
        Assert.Contains("Please enter a number from 1 to 9.", RunApp("abc", "9"));
    }

    [Fact]
    public void A_student_can_be_added_through_the_menu()
    {
        var output = RunApp("1", "100000001", "Thandi Nkosi", "9");

        Assert.Contains("Student 100000001 added.", output);
        Assert.Equal(1, Repository.CountStudents());
    }

    [Fact]
    public void A_bad_student_number_is_refused_through_the_menu()
    {
        var output = RunApp("1", "12ab", "Thandi Nkosi", "9");

        Assert.Contains("Not done: Student number must be 5 to 12 digits.", output);
        Assert.Equal(0, Repository.CountStudents());
    }

    [Fact]
    public void A_whole_session_from_empty_database_to_report_works()
    {
        var output = RunApp(
            "2", "PRG101", "Programming 1",
            "3", "PRG101", "Test 1", "100",
            "1", "100000001", "Thandi Nkosi",
            "4", "100000001", "PRG101", "Test 1", "70",
            "5", "100000001",
            "9");

        Assert.Contains("Module PRG101 added.", output);
        Assert.Contains("Added Test 1 (100%) to PRG101.", output);
        Assert.Contains("Recorded 70 for Thandi Nkosi in PRG101 / Test 1.", output);
        Assert.Contains("Average so far: 70.0% (Pass), based on 100% of the module", output);
    }

    [Fact]
    public void The_list_option_shows_modules_with_their_assessments_and_all_students()
    {
        DemoData.Load(Service);

        var output = RunApp("8", "9");

        Assert.Contains("Modules (2)", output);
        Assert.Contains("PRG101  Programming 1: Test 1 (20%), Assignment (30%), Exam (50%)", output);
        Assert.Contains("Students (4)", output);
        Assert.Contains("100000004  Nomsa Zulu", output);
    }

    [Fact]
    public void The_export_option_writes_the_file()
    {
        DemoData.Load(Service);

        var output = RunApp("7", "PRG101", "9");

        Assert.Contains("Exported 3 student(s) to", output);
        Assert.True(File.Exists(Path.Combine(ExportFolder, "PRG101_marks.csv")));
    }
}

public class DemoDataTests : DatabaseTest
{
    [Fact]
    public void The_demo_data_loads_without_any_refusals()
    {
        DemoData.Load(Service);

        Assert.Equal(4, Repository.CountStudents());
        Assert.Equal(2, Repository.GetModules().Count);
    }
}
