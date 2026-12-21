# Habit Logger

A console application for logging quantity-based habits (for example, glasses of water or kilometres run) in a local SQLite database.

## Features

- Create habits with their own unit of measurement.
- View, insert, update and delete habit records.
- Yearly report showing how often each habit was logged and the total quantity.
- Nested menus: a short main menu with a submenu for each area.
- Seed data (3 habits, 100 random records) on first run.
- Enter `0` at any prompt to cancel, or to go back or exit from a menu. Type `t` at a date prompt for today.

## Menu

| Menu | Options |
| ---- | ------- |
| Main | 1. Records, 2. Habits, 3. Yearly report, 0. Exit |
| Records | 1. View records, 2. Insert record, 3. Update record, 4. Delete record, 0. Back |
| Habits | 1. View habits, 2. Create new habit, 0. Back |

Whole-number prompts without an upper limit say "Enter a whole number of 1 or more." Prompts with a real maximum keep the two-ended message, for example "between 1 and 9999" for the year in the report.

## Requirements

- .NET SDK (the version set in `HabitTracker.csproj`)
- No separate SQLite installation. The `Microsoft.Data.Sqlite` NuGet package bundles the native library.

## Run

    cd HabitTracker
    dotnet run

## Code structure

- `Program.cs` uses top-level statements and only starts the app with `new HabitApp().Run();`.
- `Models/` holds the data records, one per file: `Habit`, `HabitRecord` and `HabitReportRow` (namespace `HabitTracker.Models`).
- `HabitApp` owns start-up, the menus and the console flow.
- `HabitRepository` owns every SQL query.
- `ConsoleInput` handles prompting and input validation.

## SQLite setup

- **Library:** `Microsoft.Data.Sqlite` (plain ADO.NET, no ORM). All queries are parameterized.
- **File name:** `habit-tracker.db`.
- **Creation:** `HabitApp` builds the path and `HabitApp.Run()` calls `HabitRepository.Initialize()`. It runs `CREATE TABLE IF NOT EXISTS`, so a missing file is created automatically and an existing one is reused.
- **Foreign keys:** SQLite disables them by default. Each connection runs `PRAGMA foreign_keys = ON;` so the `ON DELETE CASCADE` rule on `habit_records` takes effect.
- **Dates:** Stored as `TEXT` in `yyyy-MM-dd` (ISO 8601). This sorts correctly and works with SQLite's `strftime`, which the yearly report uses.

### Schema

| Table | Column | Type | Notes |
| ----- | ------ | ---- | ----- |
| habits | Id | INTEGER | Primary key, autoincrement |
| habits | Name | TEXT | Required, unique |
| habits | Unit | TEXT | Required (e.g. glasses, km) |
| habit_records | Id | INTEGER | Primary key, autoincrement |
| habit_records | HabitId | INTEGER | Foreign key to `habits.Id`, cascade delete |
| habit_records | Date | TEXT | `yyyy-MM-dd` |
| habit_records | Quantity | INTEGER | Whole number |

### Database location

The database path is resolved in the `HabitApp` constructor (`HabitApp.cs`):

    Path.Combine(Environment.CurrentDirectory, "habit-tracker.db")

This means the file is created in the **current working directory** of the process, not next to the compiled binary.

| How you start the app | Where the `.db` file ends up |
| --------------------- | ---------------------------- |
| `dotnet run` from the project folder | The project folder |
| `dotnet run` from another folder | That other folder |
| `dotnet bin/Debug/<tfm>/App.dll` from the project folder | The project folder |
| VS Code F5 | The `cwd` in `launch.json`, or the `workingDirectory` in `launchSettings.json` |

To keep the database next to the source, start the app from the project folder or set the working directory in your launch configuration. The `.db` file is generated data and is excluded through `.gitignore`.

To start over with fresh seed data, delete the file and run the app again.

## Error handling and known limits

The app validates input and handles the failures I could anticipate:

- Menu choices, numbers and dates are validated and re-prompted until valid.
- Each menu action catches `SqliteException` (for example a locked or unreachable database) and `FormatException` (malformed stored dates), reports the problem and returns to the menu.
- `HabitApp.Run()` has a last-resort catch that prints a message instead of a stack trace.
- Duplicate habit names are handled with `INSERT OR IGNORE`.

This reduces crashes but cannot guarantee that every possible exception is handled. Examples of cases that are not specifically handled:

- The database file is deleted or locked by another process while the app is running.
- The disk is full, or the folder is read-only, so SQLite cannot write the file.
- Console input is closed unexpectedly (`Ctrl+C`, redirected input). End-of-input is treated as "cancel".
- Out-of-memory conditions are deliberately not caught.

Anything that reaches the final catch in `HabitApp.Run()` ends the program with a short message.

## Tests

Unit tests use xUnit and cover the input-validation helpers in `ConsoleInput` (`ReadLine`, `ReadRequiredText`, `ReadInt`, `ReadDate`), including the open-ended and two-ended range messages. They don't touch the database. Each test replaces `Console.In` and `Console.Out` with in-memory readers and writers, then checks the returned value and the printed messages.

Run them from the `HabitTracker.engapantio` folder:

    dotnet test HabitTracker.Tests

The test project compiles `ConsoleInput.cs` directly instead of referencing the app project, and it includes a small `HabitRepository` stub that provides only the `DateFormat` constant. This avoids loading the app assembly, which a Windows Application Control policy blocked on my machine.

`HabitApp` and `HabitRepository` are not covered, because they depend on the database.

## Development reflection

**What I set out to build**

I built a console habit logger that stores quantity-based habits, such as glasses of water or kilometres run, in a local SQLite database. The goal was to practise plain ADO.NET without an ORM. That meant writing the SQL myself, using parameterized queries, and keeping the data layer separate from the console interface.

**What was hardest**

Most of the difficulty came from the environment around the code, not the code itself.

- **Working directory.** SQLite creates the database in the process's working directory. I had to learn how that differs between `dotnet run`, VS Code debugging and Visual Studio. In VS Code it means `cwd` in `launch.json` or `workingDirectory` in `launchSettings.json`. I first changed the build output path to keep files together, but that scattered `.dll` and `.exe` files across my project folder. I reverted it once I understood that `dotnet run` already starts in the project folder.
- **Git.** Without a `.gitignore`, build output and the `.db` file were tracked. I cleaned this up with `git rm --cached`, added a proper `.gitignore`, and fixed an upstream-branch mismatch error when pushing.
- **Application Control.** Windows blocked the generated `.exe` in `bin`. Setting `UseAppHost` to false made `dotnet run` start the app through the `.dll` instead.
- **Misreading my own prompts.** I thought Update was broken. Actually I had entered record ids at the habit-id prompt of Insert. This showed me that the validation message should state which values are valid.
- **Unit tests and the Application Control block**
When I added xUnit tests for `ConsoleInput`, all 30 failed. The error was `FileLoadException ... An Application Control policy has blocked this file (0x800711C7)`, and it named `HabitTracker.dll` in the test project's `bin` folder. This was the same kind of policy that had earlier blocked the generated `.exe`, which I fixed with `UseAppHost=false`. The tests themselves started and reached the call into `ConsoleInput`, so I knew my test code was not the problem. The test assembly loaded, but the app assembly, which a project reference copies next to it, did not.
I worked around it by removing the `ProjectReference` and compiling `ConsoleInput.cs` straight into the test project. `ConsoleInput` uses `HabitRepository.DateFormat`, and I didn't want to pull SQLite into the tests, so I added a small stub with only that constant. After `dotnet clean`, all 30 tests passed.
The trade-off is that the stub's date format can drift from the real one, and the tests exercise a copy of the source rather than the built app assembly. If I get a machine without the policy, I would switch back to a normal project reference and delete the stub. A cleaner long-term fix is to move shared constants and the validation helpers into a separate class library, which a test project could reference.
What I took from this: an error like this can come from the environment, not from my code. Reading the stack trace, which showed my tests running up to the assembly load, let me narrow it down before changing anything.

**What I learned**

- How to use `SqliteConnection`, `SqliteCommand` and `SqliteDataReader` directly, and why parameters protect against SQL injection.
- That SQLite doesn't enforce foreign keys unless I run `PRAGMA foreign_keys = ON` on every connection.
- Storing dates as ISO 8601 text keeps sorting simple and works with `strftime` for the yearly report.
- Following an `.editorconfig` consistently, including naming rules like `_camelCase` and `s_` fields, file-scoped namespaces and Allman braces.
- Good error handling reduces crashes but cannot cover every failure, so I documented the cases I don't handle.

**What I would improve next**

- Add unit tests by putting the repository behind an interface and testing against an in-memory SQLite database.
- Make the database path configurable, for example through an environment variable.
- Replace the generic "No habit with that id" message with one that lists the valid ids.
- Add paging or filtering to the record list, which currently prints all records.
