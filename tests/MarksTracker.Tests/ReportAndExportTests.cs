using System;
using System.IO;
using System.Linq;
using Xunit;
using MarksTracker;

namespace MarksTracker.Tests;

public class StatisticsTests
{
    [Fact]
    public void An_empty_class_gives_null_instead_of_dividing_by_zero()
    {
        Assert.Null(Statistics.Calculate(Array.Empty<decimal>()));
    }

    [Fact]
    public void Statistics_for_three_students()
    {
        var stats = Statistics.Calculate(new[] { 87.0m, 71.7m, 45.5m });

        Assert.NotNull(stats);
        Assert.Equal(3, stats!.StudentCount);
        Assert.Equal(68.1m, stats.Average);   // 204.2 / 3 = 68.07, rounded half up
        Assert.Equal(87.0m, stats.Highest);
        Assert.Equal(45.5m, stats.Lowest);
        Assert.Equal(2, stats.PassCount);
        Assert.Equal(66.7m, stats.PassRate);  // 2 of 3
    }

    [Fact]
    public void One_student_on_exactly_50_passes()
    {
        var stats = Statistics.Calculate(new[] { 50.0m });

        Assert.Equal(1, stats!.PassCount);
        Assert.Equal(100.0m, stats.PassRate);
    }

    [Fact]
    public void One_student_on_49_9_fails()
    {
        var stats = Statistics.Calculate(new[] { 49.9m });

        Assert.Equal(0, stats!.PassCount);
        Assert.Equal(0.0m, stats.PassRate);
    }
}

public class ReportServiceTests : DatabaseTest
{
    public ReportServiceTests()
    {
        DemoData.Load(Service);
    }

    [Fact]
    public void A_student_report_shows_every_mark_and_the_average_so_far()
    {
        var result = Reports.StudentReport("100000001");

        Assert.True(result.Success);
        Assert.Contains("Student report: Thandi Nkosi (100000001)", result.Message);
        Assert.Contains("PRG101  Programming 1", result.Message);
        Assert.Contains("Assignment", result.Message);
        Assert.Contains("55.5", result.Message);
        Assert.Contains("Average so far: 71.7% (Pass), based on 100% of the module", result.Message);
        Assert.Contains("DBS201  Databases 2", result.Message);
        Assert.Contains("Average so far: 60.0% (Pass), based on 100% of the module", result.Message);
    }

    [Fact]
    public void A_half_finished_module_is_labelled_as_half_finished()
    {
        var result = Reports.StudentReport("100000003");

        Assert.Contains("Average so far: 87.0% (Distinction), based on 50% of the module", result.Message);
    }

    [Fact]
    public void A_failing_student_is_reported_as_failing()
    {
        var result = Reports.StudentReport("100000002");

        Assert.Contains("Average so far: 45.5% (Fail), based on 100% of the module", result.Message);
    }

    [Fact]
    public void A_student_with_no_marks_gets_a_clear_message()
    {
        var result = Reports.StudentReport("100000004");

        Assert.True(result.Success);
        Assert.Contains("No marks recorded yet.", result.Message);
    }

    [Fact]
    public void An_unknown_student_is_reported_as_an_error()
    {
        var result = Reports.StudentReport("999999999");

        Assert.False(result.Success);
        Assert.Contains("No student", result.Message);
    }

    [Fact]
    public void The_module_report_ranks_students_and_gives_class_statistics()
    {
        var result = Reports.ModuleReport("prg101");
        var text = result.Message;

        Assert.True(result.Success);
        Assert.Contains("Assessments: Test 1 (20), Assignment (30), Exam (50)", text);
        Assert.Contains("Total weight: 100", text);
        Assert.Contains("Class statistics (3 students)", text);
        Assert.Contains("Average:   68.1%", text);
        Assert.Contains("Highest:   87.0%", text);
        Assert.Contains("Lowest:    45.5%", text);
        Assert.Contains("Pass rate: 66.7% (2 of 3)", text);

        var lerato = text.IndexOf("Lerato Mokoena", StringComparison.Ordinal);
        var thandi = text.IndexOf("Thandi Nkosi", StringComparison.Ordinal);
        var sipho = text.IndexOf("Sipho Dlamini", StringComparison.Ordinal);
        Assert.True(lerato >= 0 && lerato < thandi && thandi < sipho, "students should be ranked by average");
    }

    [Fact]
    public void Students_without_marks_are_left_out_of_the_module_report()
    {
        var result = Reports.ModuleReport("PRG101");

        Assert.DoesNotContain("Nomsa", result.Message);
    }

    [Fact]
    public void A_module_with_no_assessments_or_marks_still_gets_a_report()
    {
        Service.RegisterModule("EMPTY1", "Empty Module");

        var result = Reports.ModuleReport("EMPTY1");

        Assert.True(result.Success);
        Assert.Contains("Assessments: none yet", result.Message);
        Assert.Contains("No marks recorded yet.", result.Message);
    }

    [Fact]
    public void An_unknown_module_is_reported_as_an_error()
    {
        var result = Reports.ModuleReport("XYZ999");

        Assert.False(result.Success);
        Assert.Contains("No module", result.Message);
    }
}

public class CsvTests
{
    [Theory]
    [InlineData("Lunch", "Lunch")]
    [InlineData("Caf\u00e9", "Caf\u00e9")]
    [InlineData("", "")]
    [InlineData("=1+1", "'=1+1")]
    [InlineData("+27 82", "'+27 82")]
    [InlineData("-5 refund", "'-5 refund")]
    [InlineData("@SUM(A1)", "'@SUM(A1)")]
    [InlineData("Hello, world", "\"Hello, world\"")]
    [InlineData("She said \"hi\"", "\"She said \"\"hi\"\"\"")]
    [InlineData("line1\nline2", "\"line1\nline2\"")]
    [InlineData("=1+1, \"x\"", "\"'=1+1, \"\"x\"\"\"")]
    public void A_cell_is_made_safe_for_spreadsheets(string input, string expected)
    {
        Assert.Equal(expected, Csv.Cell(input));
    }

    [Fact]
    public void A_row_joins_safe_cells_with_commas()
    {
        Assert.Equal("a,\"b,c\",'=d", Csv.Row(new[] { "a", "b,c", "=d" }));
    }
}

public class ExportServiceTests : DatabaseTest
{
    public ExportServiceTests()
    {
        DemoData.Load(Service);
    }

    [Fact]
    public void The_module_csv_has_one_row_per_student_and_blanks_for_missing_marks()
    {
        var module = Repository.FindModuleByCode("PRG101")!;

        var csv = Exporter.BuildModuleCsv(module);

        Assert.Equal(
            "Student number,Student name,Test 1 (20%),Assignment (30%),Exam (50%),Average (%),Outcome\r\n" +
            "100000001,Thandi Nkosi,75,55.5,80,71.7,Pass\r\n" +
            "100000002,Sipho Dlamini,40,50,45,45.5,Fail\r\n" +
            "100000003,Lerato Mokoena,90,85,,87.0,Distinction\r\n",
            csv);
    }

    [Fact]
    public void A_formula_like_assessment_name_cannot_become_a_spreadsheet_formula()
    {
        var module = Repository.FindModuleByCode("DBS201")!;

        var csv = Exporter.BuildModuleCsv(module);

        Assert.Equal(
            "Student number,Student name,\"'=1+1, \"\"quoted\"\" (100%)\",Average (%),Outcome\r\n" +
            "100000001,Thandi Nkosi,60,60.0,Pass\r\n",
            csv);
    }

    [Fact]
    public void Exporting_writes_a_file_with_a_program_chosen_name_and_a_byte_order_mark()
    {
        var result = Exporter.ExportModule("prg101");

        Assert.True(result.Success);
        Assert.Contains("Exported 3 student(s)", result.Message);

        var path = Path.Combine(ExportFolder, "PRG101_marks.csv");
        Assert.True(File.Exists(path));

        var bytes = File.ReadAllBytes(path);
        Assert.Equal(0xEF, bytes[0]);
        Assert.Equal(0xBB, bytes[1]);
        Assert.Equal(0xBF, bytes[2]);
    }

    [Fact]
    public void Exporting_an_unknown_module_or_one_without_marks_is_refused()
    {
        Assert.Contains("No module", Exporter.ExportModule("XYZ999").Message);
        Assert.False(Exporter.ExportModule("../evil").Success);

        Service.RegisterModule("EMPTY1", "Empty Module");
        var empty = Exporter.ExportModule("EMPTY1");
        Assert.False(empty.Success);
        Assert.Contains("Nothing to export", empty.Message);
    }
}
