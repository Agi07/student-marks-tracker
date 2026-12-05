using System;
using System.IO;
using System.Linq;
using Xunit;
using MarksTracker;

namespace MarksTracker.Tests;

public class GradingTests
{
    [Theory]
    [InlineData(0.0, Outcome.Fail)]
    [InlineData(49.9, Outcome.Fail)]
    [InlineData(50.0, Outcome.Pass)]
    [InlineData(74.9, Outcome.Pass)]
    [InlineData(75.0, Outcome.Distinction)]
    [InlineData(100.0, Outcome.Distinction)]
    public void Outcome_follows_the_pass_and_distinction_marks(double mark, Outcome expected)
    {
        Assert.Equal(expected, Grading.GetOutcome((decimal)mark));
    }

    [Theory]
    [InlineData(-0.01, false)]
    [InlineData(0.0, true)]
    [InlineData(100.0, true)]
    [InlineData(100.01, false)]
    public void Marks_must_be_between_0_and_100(double mark, bool expected)
    {
        Assert.Equal(expected, Grading.IsValidMark((decimal)mark));
    }

    [Theory]
    [InlineData(0.0, false)]
    [InlineData(0.01, true)]
    [InlineData(100.0, true)]
    [InlineData(100.01, false)]
    public void Weights_must_be_above_0_and_at_most_100(double weight, bool expected)
    {
        Assert.Equal(expected, Grading.IsValidWeight((decimal)weight));
    }

    [Fact]
    public void Weighted_average_of_the_worked_example_is_70_5()
    {
        var results = new[]
        {
            new AssessmentResult("Test 1", 70m, 20m),
            new AssessmentResult("Assignment", 55m, 30m),
            new AssessmentResult("Exam", 80m, 50m),
        };

        Assert.Equal((decimal?)70.5m, Grading.WeightedAverage(results));
    }

    [Fact]
    public void Weighted_average_with_no_marks_is_null()
    {
        Assert.Null(Grading.WeightedAverage(Array.Empty<AssessmentResult>()));
    }

    [Fact]
    public void Weighted_average_only_counts_the_marks_entered_so_far()
    {
        var results = new[]
        {
            new AssessmentResult("Test 1", 90m, 20m),
            new AssessmentResult("Assignment", 85m, 30m),
        };

        Assert.Equal((decimal?)87.0m, Grading.WeightedAverage(results));
    }

    [Fact]
    public void Weighted_average_rounds_half_up()
    {
        // (75 x 20 + 55.5 x 30 + 80 x 50) / 100 = 71.65, which must become 71.7
        var results = new[]
        {
            new AssessmentResult("Test 1", 75m, 20m),
            new AssessmentResult("Assignment", 55.5m, 30m),
            new AssessmentResult("Exam", 80m, 50m),
        };

        Assert.Equal((decimal?)71.7m, Grading.WeightedAverage(results));
    }

    [Theory]
    [InlineData(49.95, 50.0)]
    [InlineData(0.05, 0.1)]
    [InlineData(2.25, 2.3)]
    [InlineData(2.24, 2.2)]
    public void Rounding_goes_half_up_not_to_the_nearest_even_number(double value, double expected)
    {
        Assert.Equal((decimal)expected, Grading.Round((decimal)value));
    }
}

public class ValidationTests
{
    [Theory]
    [InlineData("70", 70.0)]
    [InlineData("70.5", 70.5)]
    [InlineData("70,5", 70.5)]
    [InlineData("70.55", 70.55)]
    [InlineData(" 70 ", 70.0)]
    [InlineData("0", 0.0)]
    public void Numbers_people_type_are_understood(string text, double expected)
    {
        Assert.True(Validation.TryParseNumber(text, out var value));
        Assert.Equal((decimal)expected, value);
    }

    [Theory]
    [InlineData("")]
    [InlineData("abc")]
    [InlineData("1e3")]
    [InlineData("-5")]
    [InlineData("66.666")]
    [InlineData("1000")]
    [InlineData("7 0")]
    [InlineData("70.")]
    [InlineData(".5")]
    public void Bad_numbers_are_refused(string text)
    {
        Assert.False(Validation.TryParseNumber(text, out _));
    }

    [Fact]
    public void A_missing_number_is_refused()
    {
        Assert.False(Validation.TryParseNumber(null, out _));
    }

    [Theory]
    [InlineData("10000")]
    [InlineData("100000001")]
    [InlineData("123456789012")]
    public void Good_student_numbers_are_accepted(string number)
    {
        Assert.Null(Validation.CheckStudentNumber(number));
    }

    [Theory]
    [InlineData("1234")]
    [InlineData("1234567890123")]
    [InlineData("12ab")]
    [InlineData("")]
    [InlineData(" 12345")]
    [InlineData("12345\n")]
    [InlineData("\uFF11\uFF12\uFF13\uFF14\uFF15")]
    public void Bad_student_numbers_are_refused(string number)
    {
        Assert.NotNull(Validation.CheckStudentNumber(number));
    }

    [Fact]
    public void A_missing_student_number_is_refused()
    {
        Assert.NotNull(Validation.CheckStudentNumber(null));
    }

    [Theory]
    [InlineData("PRG101")]
    [InlineData("dbs")]
    [InlineData("ABC1234567")]
    public void Good_module_codes_are_accepted(string code)
    {
        Assert.Null(Validation.CheckModuleCode(code));
    }

    [Theory]
    [InlineData("AB")]
    [InlineData("ABCDEFGHIJK")]
    [InlineData("PRG 101")]
    [InlineData("PRG-101")]
    [InlineData("")]
    public void Bad_module_codes_are_refused(string code)
    {
        Assert.NotNull(Validation.CheckModuleCode(code));
    }

    [Theory]
    [InlineData("Thandi Nkosi")]
    [InlineData("Sipho O'Brien-Dlamini")]
    [InlineData("Zo\u00eb M\u00fcller")]
    [InlineData("Dr. A. Smith")]
    public void Real_names_are_accepted(string name)
    {
        Assert.Null(Validation.CheckPersonName(name));
    }

    [Theory]
    [InlineData("A")]
    [InlineData("Sipho <script>")]
    [InlineData("Robert'); DROP TABLE students;--")]
    [InlineData("Name1")]
    [InlineData("")]
    public void Names_with_odd_characters_are_refused(string name)
    {
        Assert.NotNull(Validation.CheckPersonName(name));
    }

    [Fact]
    public void A_name_that_is_too_long_is_refused()
    {
        Assert.NotNull(Validation.CheckPersonName(new string('a', 101)));
    }

    [Fact]
    public void A_missing_name_is_refused()
    {
        Assert.NotNull(Validation.CheckPersonName(null));
    }

    [Fact]
    public void Labels_allow_normal_text_but_not_line_breaks_or_blanks()
    {
        Assert.Null(Validation.CheckLabel("Test 1", "Name", 50));
        Assert.NotNull(Validation.CheckLabel("", "Name", 50));
        Assert.NotNull(Validation.CheckLabel("   ", "Name", 50));
        Assert.NotNull(Validation.CheckLabel("a\nb", "Name", 50));
        Assert.NotNull(Validation.CheckLabel(new string('a', 51), "Name", 50));
        Assert.NotNull(Validation.CheckLabel(null, "Name", 50));
    }
}
