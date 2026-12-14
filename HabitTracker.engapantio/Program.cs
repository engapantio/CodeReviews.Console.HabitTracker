namespace HabitTracker.engapantio;

internal static class Program
{
    private const string DatabaseFileName = "habit-tracker.db";

    private static void Main()
    {
        try
        {
            var databasePath = Path.Combine(Environment.CurrentDirectory, DatabaseFileName);
            var repository = new HabitRepository(databasePath);
            repository.Initialize();

            new HabitApp(repository).Run();
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            Console.WriteLine($"A fatal error occurred: {ex.Message}");
        }
    }
}
