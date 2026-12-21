using HabitTracker.Models;
using Microsoft.Data.Sqlite;

namespace HabitTracker;

internal sealed class HabitApp
{
    private const string DatabaseFileName = "habit-tracker.db";

    private readonly HabitRepository _repository;

    public HabitApp() =>
        _repository = new HabitRepository(Path.Combine(Environment.CurrentDirectory, DatabaseFileName));

    public void Run()
    {
        try
        {
            _repository.Initialize();
            RunMainMenu();
            Console.WriteLine("Goodbye!");
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            Console.WriteLine($"A fatal error occurred: {ex.Message}");
        }
    }

    private static void RunMenu(string title, string exitLabel, IReadOnlyList<MenuItem> items)
    {
        while (true)
        {
            ShowMenu(title, exitLabel, items);
            string choice = ConsoleInput.ReadLine("Your choice: ");

            if (choice == ConsoleInput.CancelCommand)
            {
                return;
            }

            if (int.TryParse(choice, out int number) && number >= 1 && number <= items.Count)
            {
                Safely(items[number - 1].Execute);
            }
            else
            {
                Console.WriteLine("Invalid option. Choose a number from the menu.");
            }
        }
    }

    private static void ShowMenu(string title, string exitLabel, IReadOnlyList<MenuItem> items)
    {
        Console.WriteLine();
        Console.WriteLine($"===== {title} =====");

        for (var i = 0; i < items.Count; i++)
        {
            Console.WriteLine($"{i + 1}. {items[i].Label}");
        }

        Console.WriteLine($"0. {exitLabel}");
    }

    private static void Safely(Action action)
    {
        try
        {
            action();
        }
        catch (SqliteException ex)
        {
            Console.WriteLine($"Database error: {ex.Message}");
        }
        catch (FormatException ex)
        {
            Console.WriteLine($"Stored data is invalid: {ex.Message}");
        }
    }

    private static void PrintRecords(List<HabitRecord> records)
    {
        Console.WriteLine($"{"Id",-5}{"Date",-12}{"Habit",-18}{"Quantity",-10}Unit");

        foreach (var record in records)
        {
            Console.WriteLine(
                $"{record.Id,-5}{record.Date.ToString(HabitRepository.DateFormat),-12}{record.HabitName,-18}{record.Quantity,-10}{record.Unit}");
        }
    }

    private void RunMainMenu() =>
        RunMenu(
            "HABIT LOGGER",
            "Exit",
            [
                new("Records", RunRecordsMenu),
                new("Habits", RunHabitsMenu),
                new("Yearly report", ShowReport)
            ]);

    private void RunRecordsMenu() =>
        RunMenu(
            "RECORDS",
            "Back",
            [
                new("View records", ViewRecords),
                new("Insert record", AddRecord),
                new("Update record", UpdateRecord),
                new("Delete record", DeleteRecord)
            ]);

    private void RunHabitsMenu() =>
        RunMenu(
            "HABITS",
            "Back",
            [
                new("View habits", ViewHabits),
                new("Create new habit", AddHabit)
            ]);

    private Habit? SelectHabit()
    {
        var habits = _repository.GetHabits();

        if (habits.Count == 0)
        {
            Console.WriteLine("No habits exist yet. Create one first.");
            return null;
        }

        foreach (var habit in habits)
        {
            Console.WriteLine($"{habit.Id}. {habit.Name} ({habit.Unit})");
        }

        while (true)
        {
            var id = ConsoleInput.ReadInt("Habit id", 1);

            if (id is null)
            {
                return null;
            }

            var selected = habits.Find(habit => habit.Id == id);

            if (selected is not null)
            {
                return selected;
            }

            Console.WriteLine("No habit with that id.");
        }
    }

    private List<HabitRecord> ShowRecordsOrNotify()
    {
        var records = _repository.GetRecords();

        if (records.Count == 0)
        {
            Console.WriteLine("No records found.");
        }
        else
        {
            PrintRecords(records);
        }

        return records;
    }

    private int? SelectRecordId()
    {
        var records = ShowRecordsOrNotify();

        if (records.Count == 0)
        {
            return null;
        }

        while (true)
        {
            var id = ConsoleInput.ReadInt("Record id", 1);

            if (id is null || records.Exists(record => record.Id == id))
            {
                return id;
            }

            Console.WriteLine("No record with that id.");
        }
    }

    private void ViewRecords() => ShowRecordsOrNotify();

    private void ViewHabits()
    {
        var habits = _repository.GetHabits();

        if (habits.Count == 0)
        {
            Console.WriteLine("No habits exist yet.");
            return;
        }

        foreach (var habit in habits)
        {
            Console.WriteLine($"{habit.Id}. {habit.Name} ({habit.Unit})");
        }
    }

    private void AddRecord()
    {
        if (SelectHabit() is not { } habit)
        {
            return;
        }

        if (ConsoleInput.ReadDate("Date") is not { } date)
        {
            return;
        }

        if (ConsoleInput.ReadInt($"Quantity ({habit.Unit})", 1) is not { } quantity)
        {
            return;
        }

        Console.WriteLine(_repository.AddRecord(habit.Id, date, quantity) ? "Record added." : "Record was not added.");
    }

    private void UpdateRecord()
    {
        if (SelectRecordId() is not { } id)
        {
            return;
        }

        if (ConsoleInput.ReadDate("New date") is not { } date)
        {
            return;
        }

        if (ConsoleInput.ReadInt("New quantity", 1) is not { } quantity)
        {
            return;
        }

        Console.WriteLine(_repository.UpdateRecord(id, date, quantity) ? "Record updated." : "Record not found.");
    }

    private void DeleteRecord()
    {
        if (SelectRecordId() is not { } id)
        {
            return;
        }

        Console.WriteLine(_repository.DeleteRecord(id) ? "Record deleted." : "Record not found.");
    }

    private void AddHabit()
    {
        if (ConsoleInput.ReadRequiredText("Habit name") is not { } name)
        {
            return;
        }

        if (ConsoleInput.ReadRequiredText("Unit of measurement (e.g. glasses, km)") is not { } unit)
        {
            return;
        }

        Console.WriteLine(_repository.AddHabit(name, unit) ? "Habit created." : "A habit with that name already exists.");
    }

    private void ShowReport()
    {
        if (ConsoleInput.ReadInt("Year", 1, 9999) is not { } year)
        {
            return;
        }

        var rows = _repository.GetYearlyReport(year);

        if (rows.Count == 0)
        {
            Console.WriteLine($"No records for {year}.");
            return;
        }

        Console.WriteLine($"{"Habit",-18}{"Times",-8}Total");

        foreach (var row in rows)
        {
            Console.WriteLine($"{row.HabitName,-18}{row.Occurrences,-8}{row.TotalQuantity} {row.Unit}");
        }
    }

    private sealed record MenuItem(string Label, Action Execute);
}
