using System.Globalization;
using Microsoft.Data.Sqlite;

namespace HabitTracker.engapantio;

internal sealed class HabitRepository
{
    public const string DateFormat = "yyyy-MM-dd";

    private static readonly Random s_random = new();

    private readonly string _connectionString;

    public HabitRepository(string databasePath) =>
        _connectionString = new SqliteConnectionStringBuilder { DataSource = databasePath }.ToString();

    public void Initialize()
    {
        Execute(
            """
            CREATE TABLE IF NOT EXISTS habits (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                Name TEXT NOT NULL UNIQUE,
                Unit TEXT NOT NULL
            );
            """);

        Execute(
            """
            CREATE TABLE IF NOT EXISTS habit_records (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                HabitId INTEGER NOT NULL,
                Date TEXT NOT NULL,
                Quantity INTEGER NOT NULL,
                FOREIGN KEY (HabitId) REFERENCES habits (Id) ON DELETE CASCADE
            );
            """);

        if (Count("SELECT COUNT(*) FROM habits;") == 0)
        {
            SeedData();
        }
    }

    public List<Habit> GetHabits() =>
        Query(
            "SELECT Id, Name, Unit FROM habits ORDER BY Id;",
            reader => new Habit(reader.GetInt32(0), reader.GetString(1), reader.GetString(2)));

    public bool AddHabit(string name, string unit) =>
        Execute(
            "INSERT OR IGNORE INTO habits (Name, Unit) VALUES (@name, @unit);",
            ("@name", name),
            ("@unit", unit)) > 0;

    public List<HabitRecord> GetRecords() =>
        Query(
            """
            SELECT r.Id, r.HabitId, h.Name, h.Unit, r.Date, r.Quantity
            FROM habit_records r
            JOIN habits h ON h.Id = r.HabitId
            ORDER BY r.Date DESC, r.Id DESC;
            """,
            reader => new HabitRecord(
                reader.GetInt32(0),
                reader.GetInt32(1),
                reader.GetString(2),
                reader.GetString(3),
                DateTime.ParseExact(reader.GetString(4), DateFormat, CultureInfo.InvariantCulture),
                reader.GetInt32(5)));

    public bool AddRecord(int habitId, DateTime date, int quantity) =>
        Execute(
            "INSERT INTO habit_records (HabitId, Date, Quantity) VALUES (@habitId, @date, @quantity);",
            ("@habitId", habitId),
            ("@date", FormatDate(date)),
            ("@quantity", quantity)) > 0;

    public bool UpdateRecord(int id, DateTime date, int quantity) =>
        Execute(
            "UPDATE habit_records SET Date = @date, Quantity = @quantity WHERE Id = @id;",
            ("@id", id),
            ("@date", FormatDate(date)),
            ("@quantity", quantity)) > 0;

    public bool DeleteRecord(int id) =>
        Execute("DELETE FROM habit_records WHERE Id = @id;", ("@id", id)) > 0;

    public List<HabitReportRow> GetYearlyReport(int year) =>
        Query(
            """
            SELECT h.Name, h.Unit, COUNT(r.Id), COALESCE(SUM(r.Quantity), 0)
            FROM habit_records r
            JOIN habits h ON h.Id = r.HabitId
            WHERE strftime('%Y', r.Date) = @year
            GROUP BY h.Id
            ORDER BY h.Name;
            """,
            reader => new HabitReportRow(
                reader.GetString(0),
                reader.GetString(1),
                reader.GetInt32(2),
                reader.GetInt32(3)),
            ("@year", year.ToString("D4", CultureInfo.InvariantCulture)));

    private static string FormatDate(DateTime date) => date.ToString(DateFormat, CultureInfo.InvariantCulture);

    private void SeedData()
    {
        string[][] habits =
        [
            ["Water", "glasses"],
            ["Running", "km"],
            ["Reading", "pages"]
        ];

        foreach (var habit in habits)
        {
            AddHabit(habit[0], habit[1]);
        }

        var habitIds = GetHabits().Select(habit => habit.Id).ToList();

        using var connection = OpenConnection();
        using var transaction = connection.BeginTransaction();
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = "INSERT INTO habit_records (HabitId, Date, Quantity) VALUES (@habitId, @date, @quantity);";

        var habitIdParameter = command.Parameters.Add("@habitId", SqliteType.Integer);
        var dateParameter = command.Parameters.Add("@date", SqliteType.Text);
        var quantityParameter = command.Parameters.Add("@quantity", SqliteType.Integer);

        for (var i = 0; i < 100; i++)
        {
            habitIdParameter.Value = habitIds[s_random.Next(habitIds.Count)];
            dateParameter.Value = FormatDate(DateTime.Today.AddDays(-s_random.Next(0, 365)));
            quantityParameter.Value = s_random.Next(1, 21);
            command.ExecuteNonQuery();
        }

        transaction.Commit();
    }

    private SqliteConnection OpenConnection()
    {
        var connection = new SqliteConnection(_connectionString);
        connection.Open();

        using var pragma = connection.CreateCommand();
        pragma.CommandText = "PRAGMA foreign_keys = ON;";
        pragma.ExecuteNonQuery();

        return connection;
    }

    private SqliteCommand CreateCommand(SqliteConnection connection, string sql, (string Name, object Value)[] parameters)
    {
        var command = connection.CreateCommand();
        command.CommandText = sql;

        foreach (var (name, value) in parameters)
        {
            command.Parameters.AddWithValue(name, value);
        }

        return command;
    }

    private int Execute(string sql, params (string Name, object Value)[] parameters)
    {
        using var connection = OpenConnection();
        using var command = CreateCommand(connection, sql, parameters);
        return command.ExecuteNonQuery();
    }

    private int Count(string sql, params (string Name, object Value)[] parameters)
    {
        using var connection = OpenConnection();
        using var command = CreateCommand(connection, sql, parameters);
        return Convert.ToInt32(command.ExecuteScalar(), CultureInfo.InvariantCulture);
    }

    private List<T> Query<T>(string sql, Func<SqliteDataReader, T> map, params (string Name, object Value)[] parameters)
    {
        var results = new List<T>();

        using var connection = OpenConnection();
        using var command = CreateCommand(connection, sql, parameters);
        using var reader = command.ExecuteReader();

        while (reader.Read())
        {
            results.Add(map(reader));
        }

        return results;
    }
}
