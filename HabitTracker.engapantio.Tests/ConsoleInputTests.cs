using System.Globalization;

namespace HabitTracker.engapantio.Tests;

// Console.In and Console.Out are process-wide, so these tests must not run in parallel.
[Collection("Console")]
public class ConsoleInputTests
{
    private static (T Result, string Output) RunWithConsole<T>(string[] inputLines, Func<T> action)
    {
        TextReader originalIn = Console.In;
        TextWriter originalOut = Console.Out;

        try
        {
            using var reader = new StringReader(string.Join(Environment.NewLine, inputLines));
            using var writer = new StringWriter(CultureInfo.InvariantCulture);
            Console.SetIn(reader);
            Console.SetOut(writer);

            T result = action();

            return (result, writer.ToString());
        }
        finally
        {
            Console.SetIn(originalIn);
            Console.SetOut(originalOut);
        }
    }

    [Fact]
    public void ReadLine_TrimsWhitespace()
    {
        (string result, _) = RunWithConsole(["  hello  "], () => ConsoleInput.ReadLine("> "));

        Assert.Equal("hello", result);
    }

    [Fact]
    public void ReadLine_WritesPrompt()
    {
        (_, string output) = RunWithConsole(["x"], () => ConsoleInput.ReadLine("Your choice: "));

        Assert.Equal("Your choice: ", output);
    }

    [Fact]
    public void ReadLine_ReturnsCancelCommand_WhenInputEnds()
    {
        (string result, _) = RunWithConsole([], () => ConsoleInput.ReadLine("> "));

        Assert.Equal(ConsoleInput.CancelCommand, result);
    }

    [Fact]
    public void ReadRequiredText_ReturnsEnteredText()
    {
        (string? result, _) = RunWithConsole(["Running"], () => ConsoleInput.ReadRequiredText("Habit name"));

        Assert.Equal("Running", result);
    }

    [Fact]
    public void ReadRequiredText_ReturnsNull_WhenCancelled()
    {
        (string? result, _) = RunWithConsole(["0"], () => ConsoleInput.ReadRequiredText("Habit name"));

        Assert.Null(result);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void ReadRequiredText_RejectsBlankInput_ThenAcceptsValidInput(string blank)
    {
        (string? result, string output) = RunWithConsole([blank, "Reading"], () => ConsoleInput.ReadRequiredText("Habit name"));

        Assert.Equal("Reading", result);
        Assert.Contains("Value cannot be empty.", output);
    }

    [Theory]
    [InlineData("5", 5)]
    [InlineData("1", 1)]
    [InlineData("20", 20)]
    [InlineData(" 7 ", 7)]
    public void ReadInt_ReturnsValue_WhenWithinRange(string input, int expected)
    {
        (int? result, _) = RunWithConsole([input], () => ConsoleInput.ReadInt("Quantity", 1, 20));

        Assert.Equal(expected, result);
    }

    [Theory]
    [InlineData("abc")]
    [InlineData("1.5")]
    [InlineData("")]
    [InlineData("99999999999")]
    public void ReadInt_RejectsNonIntegerInput_ThenAcceptsValidInput(string invalid)
    {
        (int? result, string output) = RunWithConsole([invalid, "3"], () => ConsoleInput.ReadInt("Quantity", 1, 20));

        Assert.Equal(3, result);
        Assert.Contains("Enter a whole number between 1 and 20.", output);
    }

    [Theory]
    [InlineData("-5")]
    [InlineData("21")]
    public void ReadInt_RejectsOutOfRangeValues_ThenAcceptsValidInput(string outOfRange)
    {
        (int? result, string output) = RunWithConsole([outOfRange, "10"], () => ConsoleInput.ReadInt("Quantity", 1, 20));

        Assert.Equal(10, result);
        Assert.Contains("Enter a whole number between 1 and 20.", output);
    }

    [Fact]
    public void ReadInt_ReturnsNull_WhenCancelled()
    {
        (int? result, _) = RunWithConsole(["0"], () => ConsoleInput.ReadInt("Quantity", 1));

        Assert.Null(result);
    }

    [Fact]
    public void ReadInt_UsesIntMaxValueAsDefaultMaximum()
    {
        (int? result, string output) = RunWithConsole(["2147483647"], () => ConsoleInput.ReadInt("Quantity", 1));

        Assert.Equal(int.MaxValue, result);
        Assert.DoesNotContain("Enter a whole number", output);
    }

    [Fact]
    public void ReadInt_ShowsOpenEndedMessage_WhenNoMaximumIsPassed()
    {
        (int? result, string output) = RunWithConsole(["abc", "3"], () => ConsoleInput.ReadInt("Quantity", 1));

        Assert.Equal(3, result);
        Assert.Contains("Enter a whole number of 1 or more.", output);
        Assert.DoesNotContain("between", output);
    }

    [Fact]
    public void ReadInt_ShowsTwoEndedMessage_WhenRealMaximumIsPassed()
    {
        (int? result, string output) = RunWithConsole(["10000", "2026"], () => ConsoleInput.ReadInt("Year", 1, 9999));

        Assert.Equal(2026, result);
        Assert.Contains("Enter a whole number between 1 and 9999.", output);
    }

    [Fact]
    public void ReadDate_ParsesExpectedFormat()
    {
        (DateTime? result, _) = RunWithConsole(["2026-12-14"], () => ConsoleInput.ReadDate("Date"));

        Assert.Equal(new DateTime(2026, 12, 14), result);
    }

    [Theory]
    [InlineData("t")]
    [InlineData("T")]
    public void ReadDate_ReturnsToday_ForShortcut(string shortcut)
    {
        DateTime before = DateTime.Today;

        (DateTime? result, _) = RunWithConsole([shortcut], () => ConsoleInput.ReadDate("Date"));

        DateTime after = DateTime.Today;
        Assert.InRange(result!.Value, before, after);
    }

    [Theory]
    [InlineData("14-12-2026")]
    [InlineData("2026/12/14")]
    [InlineData("2026-13-01")]
    [InlineData("2026-02-30")]
    [InlineData("tomorrow")]
    [InlineData("")]
    public void ReadDate_RejectsInvalidDates_ThenAcceptsValidInput(string invalid)
    {
        (DateTime? result, string output) = RunWithConsole([invalid, "2026-01-05"], () => ConsoleInput.ReadDate("Date"));

        Assert.Equal(new DateTime(2026, 1, 5), result);
        Assert.Contains($"Invalid date. Use the format {HabitRepository.DateFormat}.", output);
    }

    [Fact]
    public void ReadDate_ReturnsNull_WhenCancelled()
    {
        (DateTime? result, _) = RunWithConsole(["0"], () => ConsoleInput.ReadDate("Date"));

        Assert.Null(result);
    }

    [Fact]
    public void ReadDate_PromptMentionsFormatAndShortcuts()
    {
        (_, string output) = RunWithConsole(["0"], () => ConsoleInput.ReadDate("Date"));

        Assert.Contains(HabitRepository.DateFormat, output);
        Assert.Contains("'t' for today", output);
    }
}
