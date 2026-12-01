using Microsoft.Data.Sqlite;

namespace MarksTracker;

/// <summary>Knows where the database file is, and how to open it and create the tables.</summary>
public sealed class Database
{
    private readonly string _connectionString;

    public Database(string filePath)
    {
        _connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = filePath,
            ForeignKeys = true, // SQLite ignores foreign keys unless this is switched on
        }.ToString();
    }

    public SqliteConnection Open()
    {
        var connection = new SqliteConnection(_connectionString);
        connection.Open();
        return connection;
    }

    /// <summary>Create the tables if they do not exist yet. Safe to run every time.</summary>
    public void Initialise()
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = Schema;
        command.ExecuteNonQuery();
    }

    private const string Schema = """
        CREATE TABLE IF NOT EXISTS students (
            id             INTEGER PRIMARY KEY AUTOINCREMENT,
            student_number TEXT NOT NULL UNIQUE CHECK (length(trim(student_number)) > 0),
            full_name      TEXT NOT NULL CHECK (length(trim(full_name)) > 0)
        );

        CREATE TABLE IF NOT EXISTS modules (
            id   INTEGER PRIMARY KEY AUTOINCREMENT,
            code TEXT NOT NULL UNIQUE CHECK (length(trim(code)) > 0),
            name TEXT NOT NULL CHECK (length(trim(name)) > 0)
        );

        CREATE TABLE IF NOT EXISTS assessments (
            id                INTEGER PRIMARY KEY AUTOINCREMENT,
            module_id         INTEGER NOT NULL REFERENCES modules(id) ON DELETE CASCADE,
            name              TEXT NOT NULL CHECK (length(trim(name)) > 0),
            weight_hundredths INTEGER NOT NULL CHECK (weight_hundredths BETWEEN 1 AND 10000),
            UNIQUE (module_id, name)
        );

        CREATE TABLE IF NOT EXISTS marks (
            id              INTEGER PRIMARY KEY AUTOINCREMENT,
            student_id      INTEGER NOT NULL REFERENCES students(id) ON DELETE CASCADE,
            assessment_id   INTEGER NOT NULL REFERENCES assessments(id) ON DELETE CASCADE,
            mark_hundredths INTEGER NOT NULL CHECK (mark_hundredths BETWEEN 0 AND 10000),
            UNIQUE (student_id, assessment_id)
        );
        """;
}