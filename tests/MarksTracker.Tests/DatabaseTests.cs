using System;
using System.IO;
using System.Linq;
using Microsoft.Data.Sqlite;
using Xunit;
using MarksTracker;

namespace MarksTracker.Tests;

public class HundredthsTests
{
    [Fact]
    public void Values_are_stored_as_whole_hundredths_and_come_back_unchanged()
    {
        Assert.Equal(6750, Hundredths.ToStorage(67.5m));
        Assert.Equal(5, Hundredths.ToStorage(0.05m));
        Assert.Equal(10000, Hundredths.ToStorage(100m));
        Assert.Equal(67.5m, Hundredths.FromStorage(6750));
        Assert.Equal(0.05m, Hundredths.FromStorage(5));
    }
}

public class RepositoryTests : DatabaseTest
{
    [Fact]
    public void A_student_number_can_only_be_used_once()
    {
        Assert.True(Repository.AddStudent("100000001", "Thandi Nkosi"));
        Assert.False(Repository.AddStudent("100000001", "Someone Else"));
        Assert.Equal(1, Repository.CountStudents());
    }

    [Fact]
    public void A_module_code_can_only_be_used_once()
    {
        Assert.True(Repository.AddModule("PRG101", "Programming 1"));
        Assert.False(Repository.AddModule("PRG101", "Another Name"));
        Assert.Single(Repository.GetModules());
    }

    [Fact]
    public void Students_and_modules_come_back_sorted()
    {
        Repository.AddStudent("100000002", "Sipho Dlamini");
        Repository.AddStudent("100000001", "Thandi Nkosi");
        Repository.AddModule("PRG101", "Programming 1");
        Repository.AddModule("DBS201", "Databases 2");

        Assert.Equal("100000001", Repository.GetStudents()[0].StudentNumber);
        Assert.Equal("DBS201", Repository.GetModules()[0].Code);
    }

    [Fact]
    public void A_student_can_be_found_by_number_and_a_missing_one_gives_null()
    {
        Repository.AddStudent("100000001", "Thandi Nkosi");

        Assert.Equal("Thandi Nkosi", Repository.FindStudentByNumber("100000001")?.FullName);
        Assert.Null(Repository.FindStudentByNumber("999999999"));
    }

    [Theory]
    [InlineData("' OR '1'='1")]
    [InlineData("x'; DROP TABLE students; --")]
    public void SQL_injection_text_is_only_ever_text(string attack)
    {
        Repository.AddStudent("100000001", "Thandi Nkosi");

        Assert.Null(Repository.FindStudentByNumber(attack));
        Assert.Equal(1, Repository.CountStudents());
    }

    [Fact]
    public void SQL_text_can_be_stored_safely_as_plain_data()
    {
        const string attackName = "Robert'); DROP TABLE students;--";

        Assert.True(Repository.AddStudent("100000009", attackName));

        Assert.Equal(1, Repository.CountStudents());
        Assert.Equal(attackName, Repository.FindStudentByNumber("100000009")?.FullName);
    }

    [Fact]
    public void An_assessment_name_can_only_be_used_once_per_module_but_may_repeat_across_modules()
    {
        Repository.AddModule("PRG101", "Programming 1");
        Repository.AddModule("DBS201", "Databases 2");
        var prg = Repository.FindModuleByCode("PRG101")!;
        var dbs = Repository.FindModuleByCode("DBS201")!;

        Assert.True(Repository.AddAssessment(prg.Id, "Test 1", 20m));
        Assert.False(Repository.AddAssessment(prg.Id, "Test 1", 30m));
        Assert.True(Repository.AddAssessment(dbs.Id, "Test 1", 20m));
    }

    [Fact]
    public void Total_weight_adds_up_the_assessments_in_one_module()
    {
        Repository.AddModule("PRG101", "Programming 1");
        var module = Repository.FindModuleByCode("PRG101")!;

        Assert.Equal(0m, Repository.TotalWeight(module.Id));
        Repository.AddAssessment(module.Id, "Test 1", 20m);
        Repository.AddAssessment(module.Id, "Assignment", 30.5m);

        Assert.Equal(50.5m, Repository.TotalWeight(module.Id));
    }

    [Fact]
    public void Saving_a_mark_twice_replaces_it_instead_of_adding_a_second_one()
    {
        var (student, module, assessment) = SetUpOneMarkSlot();

        Repository.SetMark(student.Id, assessment.Id, 60m);
        Repository.SetMark(student.Id, assessment.Id, 72.5m);

        var results = Repository.GetResults(student.Id, module.Id);
        Assert.Single(results);
        Assert.Equal(72.5m, results[0].Mark);
        Assert.Equal(20m, results[0].Weight);
    }

    [Fact]
    public void The_database_itself_refuses_a_mark_above_100()
    {
        var (student, _, assessment) = SetUpOneMarkSlot();

        using var connection = Database.Open();
        using var command = connection.CreateCommand();
        command.CommandText =
            "INSERT INTO marks (student_id, assessment_id, mark_hundredths) VALUES ($s, $a, 10001)";
        command.Parameters.AddWithValue("$s", student.Id);
        command.Parameters.AddWithValue("$a", assessment.Id);

        Assert.Throws<SqliteException>(() => { command.ExecuteNonQuery(); });
    }

    [Fact]
    public void The_database_itself_refuses_a_mark_for_a_student_who_does_not_exist()
    {
        var (_, _, assessment) = SetUpOneMarkSlot();

        using var connection = Database.Open();
        using var command = connection.CreateCommand();
        command.CommandText =
            "INSERT INTO marks (student_id, assessment_id, mark_hundredths) VALUES (999, $a, 5000)";
        command.Parameters.AddWithValue("$a", assessment.Id);

        Assert.Throws<SqliteException>(() => { command.ExecuteNonQuery(); });
    }

    private (Student Student, Module Module, Assessment Assessment) SetUpOneMarkSlot()
    {
        Repository.AddStudent("100000001", "Thandi Nkosi");
        Repository.AddModule("PRG101", "Programming 1");
        var student = Repository.FindStudentByNumber("100000001")!;
        var module = Repository.FindModuleByCode("PRG101")!;
        Repository.AddAssessment(module.Id, "Test 1", 20m);
        var assessment = Repository.GetAssessments(module.Id).Single();
        return (student, module, assessment);
    }
}

public class MarksServiceTests : DatabaseTest
{
    [Fact]
    public void A_student_is_registered_with_trimmed_number_and_tidy_name()
    {
        var result = Service.RegisterStudent(" 100000001 ", "  Thandi    Nkosi ");

        Assert.True(result.Success);
        Assert.Equal("Thandi Nkosi", Repository.FindStudentByNumber("100000001")?.FullName);
    }

    [Fact]
    public void Bad_student_details_are_refused_with_a_clear_message()
    {
        var badNumber = Service.RegisterStudent("12ab", "Thandi Nkosi");
        Assert.False(badNumber.Success);
        Assert.Contains("5 to 12 digits", badNumber.Message);

        Assert.False(Service.RegisterStudent("100000001", "Sipho <script>").Success);
        Assert.False(Service.RegisterStudent("100000001", "Robert'); DROP TABLE students;--").Success);
        Assert.Equal(0, Repository.CountStudents());
    }

    [Fact]
    public void A_duplicate_student_number_is_refused()
    {
        Assert.True(Service.RegisterStudent("100000001", "Thandi Nkosi").Success);

        var again = Service.RegisterStudent("100000001", "Someone Else");

        Assert.False(again.Success);
        Assert.Contains("already exists", again.Message);
    }

    [Fact]
    public void A_module_code_is_stored_in_capitals_and_duplicates_ignore_case()
    {
        Assert.True(Service.RegisterModule("prg101", "Programming 1").Success);

        Assert.NotNull(Repository.FindModuleByCode("PRG101"));
        Assert.False(Service.RegisterModule("Prg101", "Other").Success);
    }

    [Fact]
    public void Assessment_weights_can_never_add_up_to_more_than_100()
    {
        SetUpModuleAndStudent(); // 20 + 30 + 50 = 100

        var extra = Service.AddAssessment("PRG101", "Extra", "5");

        Assert.False(extra.Success);
        Assert.Contains("more than 100", extra.Message);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("101")]
    [InlineData("abc")]
    [InlineData("-5")]
    [InlineData("")]
    public void A_bad_weight_is_refused(string weight)
    {
        Service.RegisterModule("PRG101", "Programming 1");

        Assert.False(Service.AddAssessment("PRG101", "Test 1", weight).Success);
    }

    [Fact]
    public void An_assessment_name_cannot_repeat_in_a_module_even_in_a_different_case()
    {
        Service.RegisterModule("PRG101", "Programming 1");
        Assert.True(Service.AddAssessment("PRG101", "Test 1", "20").Success);

        Assert.False(Service.AddAssessment("PRG101", "test 1", "10").Success);
    }

    [Fact]
    public void An_assessment_for_an_unknown_module_is_refused()
    {
        var result = Service.AddAssessment("XYZ999", "Test 1", "20");

        Assert.False(result.Success);
        Assert.Contains("No module", result.Message);
    }

    [Fact]
    public void A_mark_is_recorded_and_the_assessment_name_ignores_case()
    {
        SetUpModuleAndStudent();

        var result = Service.RecordMark("100000001", "prg101", "assignment", "55,5");

        Assert.True(result.Success);
        var student = Repository.FindStudentByNumber("100000001")!;
        var module = Repository.FindModuleByCode("PRG101")!;
        var saved = Repository.GetResults(student.Id, module.Id).Single();
        Assert.Equal("Assignment", saved.Name);
        Assert.Equal(55.5m, saved.Mark);
    }

    [Fact]
    public void Recording_a_mark_again_changes_the_average()
    {
        SetUpModuleAndStudent();
        Service.RecordMark("100000001", "PRG101", "Test 1", "70");
        Service.RecordMark("100000001", "PRG101", "Assignment", "55.5");
        Service.RecordMark("100000001", "PRG101", "Exam", "80");
        var student = Repository.FindStudentByNumber("100000001")!;
        var module = Repository.FindModuleByCode("PRG101")!;

        Assert.Equal(
            (decimal?)70.7m, Grading.WeightedAverage(Repository.GetResults(student.Id, module.Id)));

        Service.RecordMark("100000001", "PRG101", "Test 1", "75");

        Assert.Equal(
            (decimal?)71.7m, Grading.WeightedAverage(Repository.GetResults(student.Id, module.Id)));
    }

    [Theory]
    [InlineData("101")]
    [InlineData("abc")]
    [InlineData("66.666")]
    [InlineData("-5")]
    [InlineData("")]
    [InlineData("1e3")]
    public void A_bad_mark_is_refused_and_nothing_is_saved(string mark)
    {
        SetUpModuleAndStudent();

        var result = Service.RecordMark("100000001", "PRG101", "Test 1", mark);

        Assert.False(result.Success);
        var student = Repository.FindStudentByNumber("100000001")!;
        var module = Repository.FindModuleByCode("PRG101")!;
        Assert.Empty(Repository.GetResults(student.Id, module.Id));
    }

    [Fact]
    public void A_mark_for_an_unknown_student_module_or_assessment_is_refused()
    {
        SetUpModuleAndStudent();

        Assert.Contains("No student", Service.RecordMark("999999999", "PRG101", "Test 1", "50").Message);
        Assert.Contains("No module", Service.RecordMark("100000001", "XYZ999", "Test 1", "50").Message);
        Assert.Contains("no assessment", Service.RecordMark("100000001", "PRG101", "Quiz", "50").Message);
    }

    [Fact]
    public void Typed_line_breaks_cannot_forge_extra_lines_in_a_message()
    {
        SetUpModuleAndStudent();

        var result = Service.RecordMark("12345\nFAKE LOG LINE", "PRG101", "Test 1", "50");

        Assert.False(result.Success);
        Assert.DoesNotContain("\n", result.Message);
        Assert.DoesNotContain("\r", result.Message);
    }

    [Fact]
    public void SQL_injection_through_the_service_changes_nothing()
    {
        SetUpModuleAndStudent();

        var result = Service.RecordMark("' OR '1'='1", "PRG101", "Test 1", "50");

        Assert.False(result.Success);
        Assert.Equal(1, Repository.CountStudents());
    }
}
