namespace HabitTracker.Models;

internal sealed record HabitRecord(int Id, int HabitId, string HabitName, string Unit, DateTime Date, int Quantity);
