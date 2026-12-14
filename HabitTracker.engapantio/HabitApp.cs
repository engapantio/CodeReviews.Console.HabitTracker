using Microsoft.Data.Sqlite;

namespace HabitTracker.engapantio;

internal sealed class HabitApp
{
    private readonly HabitRepository _repository;

    public HabitApp(HabitRepository repository) => _repository = repository;

    public void Run()
    {
        var running = true;

        while (running)
        {
            ShowMenu();
            var choice = ConsoleInput.ReadLine("Your choice: ");

            switch (choice)
            {
                case "0":
                    running = false;
                    break;
                case "1":
                    Safely(ViewRecords);
                    break;
                case "2":
                    Safely(AddRecord);
                    break;
                case "3":
                    Safely(UpdateRecord);
                    break;
                case "4":
                    Safely(DeleteRecord);
                    break;
                case "5":
                    Safely(AddHabit);
                    break;
                case "6":
                    Safely(ShowReport);
                    break;
                default:
                    Console.WriteLine("Invalid option. Choose a number from the menu.");
                    break;
            }
        }

        Console.WriteLine("Goodbye!");
    }

    private static void ShowMenu() =>
        Console.WriteLine(
            """

            ===== HABIT LOGGER =====
            1. View records
            2. Insert record
            3. Update record
            4. Delete record
            5. Create new habit
            6. Yearly report
            0. Exit
            """);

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
}
