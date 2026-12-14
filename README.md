# Habit Logger

A console app for logging quantity-based habits (for example, glasses of water per day) in a local SQLite database.

## How it works

- On start-up the app creates `habit-logger.db` in the working directory if it is missing, then creates the `habits` and `habit_records` tables.
- On first creation it seeds three habits (Water, Running, Reading) and 100 random records.
- All data access uses ADO.NET (`Microsoft.Data.Sqlite`) with parameterized queries. No ORM is used.

## Menu

| Option | Action |
| ------ | ------ |
| 1 | View all records |
| 2 | Insert a record (pick habit, date, quantity) |
| 3 | Update a record |
| 4 | Delete a record |
| 5 | Create a new habit with its own unit |
| 6 | Yearly report (occurrences and total per habit) |
| 0 | Exit |

Enter `0` at any prompt to cancel. When a date is requested, type `t` for today's date.

## Run

    dotnet run

## Error handling

Menu choices, numbers and dates are validated. Database errors are caught and reported without ending the program.
