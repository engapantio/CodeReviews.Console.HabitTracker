namespace HabitTracker.engapantio;

internal sealed record Habit(int Id, string Name, string Unit);

internal sealed record HabitRecord(int Id, int HabitId, string HabitName, string Unit, DateTime Date, int Quantity);

internal sealed record HabitReportRow(string HabitName, string Unit, int Occurrences, int TotalQuantity);
