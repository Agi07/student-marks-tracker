using Microsoft.Data.Sqlite;

namespace MarksTracker;

/// <summary>All the database queries. User input only ever travels as a parameter.</summary>
public sealed class Repository
{
    private const int ConstraintError = 19;        // SQLITE_CONSTRAINT
    private const int UniqueConstraintError = 2067; // SQLITE_CONSTRAINT_UNIQUE

    private readonly Database _database;

    public Repository(Database database) => _database = database;

    // ---------- Students ----------

    /// <summary>Returns false if a student with that number already exists.</summary>
    public bool AddStudent(string studentNumber, string fullName) =>
        Insert(
            "INSERT INTO students (student_number, full_name) VALUES ($number, $name)",
            ("$number", studentNumber),
            ("$name", fullName));

    public IReadOnlyList<Student> GetStudents()
    {
        using var connection = _database.Open();
        using var command = connection.CreateCommand();
        command.CommandText =
            "SELECT id, student_number, full_name FROM students ORDER BY student_number";

        using var reader = command.ExecuteReader();
        var students = new List<Student>();
        while (reader.Read())
        {
            students.Add(ReadStudent(reader));
        }
        return students;
    }

    public Student? FindStudentByNumber(string studentNumber)
    {
        using var connection = _database.Open();
        using var command = connection.CreateCommand();
        command.CommandText =
            "SELECT id, student_number, full_name FROM students WHERE student_number = $number";
        command.Parameters.AddWithValue("$number", studentNumber);

        using var reader = command.ExecuteReader();
        return reader.Read() ? ReadStudent(reader) : null;
    }

    public int CountStudents()
    {
        using var connection = _database.Open();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT COUNT(*) FROM students";
        return Convert.ToInt32(command.ExecuteScalar());
    }

    // ---------- Modules ----------

    /// <summary>Returns false if a module with that code already exists.</summary>
    public bool AddModule(string code, string name) =>
        Insert(
            "INSERT INTO modules (code, name) VALUES ($code, $name)",
            ("$code", code),
            ("$name", name));

    public IReadOnlyList<Module> GetModules()
    {
        using var connection = _database.Open();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT id, code, name FROM modules ORDER BY code";

        using var reader = command.ExecuteReader();
        var modules = new List<Module>();
        while (reader.Read())
        {
            modules.Add(ReadModule(reader));
        }
        return modules;
    }

    public Module? FindModuleByCode(string code)
    {
        using var connection = _database.Open();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT id, code, name FROM modules WHERE code = $code";
        command.Parameters.AddWithValue("$code", code);

        using var reader = command.ExecuteReader();
        return reader.Read() ? ReadModule(reader) : null;
    }

    // ---------- Helpers ----------

    private static Student ReadStudent(SqliteDataReader reader) =>
        new(reader.GetInt32(0), reader.GetString(1), reader.GetString(2));

    private static Module ReadModule(SqliteDataReader reader) =>
        new(reader.GetInt32(0), reader.GetString(1), reader.GetString(2));

    /// <summary>Runs an INSERT. Returns false only when a UNIQUE rule is broken.</summary>
    private bool Insert(string sql, params (string Name, object Value)[] parameters)
    {
        try
        {
            using var connection = _database.Open();
            using var command = connection.CreateCommand();
            command.CommandText = sql;
            foreach (var (name, value) in parameters)
            {
                command.Parameters.AddWithValue(name, value);
            }
            command.ExecuteNonQuery();
            return true;
        }
        catch (SqliteException error) when (
            error.SqliteErrorCode == ConstraintError &&
            error.SqliteExtendedErrorCode == UniqueConstraintError)
        {
            return false;
        }
    }
}