using System.Globalization;

namespace HabitTracker.engapantio;

internal static class ConsoleInput
{
    public const string CancelCommand = "0";

    public static string ReadLine(string prompt)
    {
        Console.Write(prompt);
        return Console.ReadLine()?.Trim() ?? CancelCommand;
    }

    public static string? ReadRequiredText(string prompt)
    {
        while (true)
        {
            var input = ReadLine($"{prompt} (0 to cancel): ");

            if (input == CancelCommand)
            {
                return null;
            }

            if (!string.IsNullOrWhiteSpace(input))
            {
                return input;
            }

            Console.WriteLine("Value cannot be empty.");
        }
    }

    public static int? ReadInt(string prompt, int min, int max = int.MaxValue)
    {
        while (true)
        {
            var input = ReadLine($"{prompt} (0 to cancel): ");

            if (input == CancelCommand)
            {
                return null;
            }

            if (int.TryParse(input, NumberStyles.Integer, CultureInfo.InvariantCulture, out var value)
                && value >= min
                && value <= max)
            {
                return value;
            }

            Console.WriteLine(BuildRangeMessage(min, max));
        }
    }

    public static DateTime? ReadDate(string prompt)
    {
        while (true)
        {
            var input = ReadLine($"{prompt} ({HabitRepository.DateFormat}, 't' for today, 0 to cancel): ");

            if (input == CancelCommand)
            {
                return null;
            }

            if (input.Equals("t", StringComparison.OrdinalIgnoreCase))
            {
                return DateTime.Today;
            }

            if (DateTime.TryParseExact(
                input,
                HabitRepository.DateFormat,
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out var date))
            {
                return date;
            }

            Console.WriteLine($"Invalid date. Use the format {HabitRepository.DateFormat}.");
        }
    }

    // Without a real upper bound, "between 1 and 2147483647" would only be noise.
    private static string BuildRangeMessage(int min, int max) =>
        max == int.MaxValue
            ? $"Enter a whole number of {min} or more."
            : $"Enter a whole number between {min} and {max}.";
}
