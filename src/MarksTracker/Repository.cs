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

    // ---------- Assessments ----------

    /// <summary>Returns false if the module already has an assessment with that name.</summary>
    public bool AddAssessment(int moduleId, string name, decimal weight) =>
        Insert(
            "INSERT INTO assessments (module_id, name, weight_hundredths) VALUES ($module, $name, $weight)",
            ("$module", moduleId),
            ("$name", name),
            ("$weight", Hundredths.ToStorage(weight)));

    public IReadOnlyList<Assessment> GetAssessments(int moduleId)
    {
        using var connection = _database.Open();
        using var command = connection.CreateCommand();
        command.CommandText =
            "SELECT id, module_id, name, weight_hundredths FROM assessments WHERE module_id = $module ORDER BY id";
        command.Parameters.AddWithValue("$module", moduleId);

        using var reader = command.ExecuteReader();
        var assessments = new List<Assessment>();
        while (reader.Read())
        {
            assessments.Add(new Assessment(
                reader.GetInt32(0),
                reader.GetInt32(1),
                reader.GetString(2),
                Hundredths.FromStorage(reader.GetInt32(3))));
        }
        return assessments;
    }

    /// <summary>The weights of all assessments in a module added together.</summary>
    public decimal TotalWeight(int moduleId)
    {
        using var connection = _database.Open();
        using var command = connection.CreateCommand();
        command.CommandText =
            "SELECT COALESCE(SUM(weight_hundredths), 0) FROM assessments WHERE module_id = $module";
        command.Parameters.AddWithValue("$module", moduleId);
        return Hundredths.FromStorage(Convert.ToInt32(command.ExecuteScalar()));
    }

    // ---------- Marks ----------

    /// <summary>Saves a mark. Saving again for the same student and assessment replaces it.</summary>
    public void SetMark(int studentId, int assessmentId, decimal mark)
    {
        using var connection = _database.Open();
        using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO marks (student_id, assessment_id, mark_hundredths)
            VALUES ($student, $assessment, $mark)
            ON CONFLICT (student_id, assessment_id)
            DO UPDATE SET mark_hundredths = excluded.mark_hundredths
            """;
        command.Parameters.AddWithValue("$student", studentId);
        command.Parameters.AddWithValue("$assessment", assessmentId);
        command.Parameters.AddWithValue("$mark", Hundredths.ToStorage(mark));
        command.ExecuteNonQuery();
    }

    /// <summary>One student's marks in one module, in the order the assessments were created.</summary>
    public IReadOnlyList<AssessmentResult> GetResults(int studentId, int moduleId)
    {
        using var connection = _database.Open();
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT a.name, m.mark_hundredths, a.weight_hundredths
            FROM marks m
            JOIN assessments a ON a.id = m.assessment_id
            WHERE m.student_id = $student AND a.module_id = $module
            ORDER BY a.id
            """;
        command.Parameters.AddWithValue("$student", studentId);
        command.Parameters.AddWithValue("$module", moduleId);

        using var reader = command.ExecuteReader();
        var results = new List<AssessmentResult>();
        while (reader.Read())
        {
            results.Add(new AssessmentResult(
                reader.GetString(0),
                Hundredths.FromStorage(reader.GetInt32(1)),
                Hundredths.FromStorage(reader.GetInt32(2))));
        }
        return results;
    }

    // ---------- For reports ----------

    /// <summary>The modules in which a student has at least one mark.</summary>
    public IReadOnlyList<Module> GetModulesWithMarks(int studentId)
    {
        using var connection = _database.Open();
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT DISTINCT mo.id, mo.code, mo.name
            FROM marks m
            JOIN assessments a ON a.id = m.assessment_id
            JOIN modules mo ON mo.id = a.module_id
            WHERE m.student_id = $student
            ORDER BY mo.code
            """;
        command.Parameters.AddWithValue("$student", studentId);

        using var reader = command.ExecuteReader();
        var modules = new List<Module>();
        while (reader.Read())
        {
            modules.Add(ReadModule(reader));
        }
        return modules;
    }

    /// <summary>The students who have at least one mark in a module.</summary>
    public IReadOnlyList<Student> GetStudentsWithMarks(int moduleId)
    {
        using var connection = _database.Open();
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT DISTINCT s.id, s.student_number, s.full_name
            FROM marks m
            JOIN assessments a ON a.id = m.assessment_id
            JOIN students s ON s.id = m.student_id
            WHERE a.module_id = $module
            ORDER BY s.student_number
            """;
        command.Parameters.AddWithValue("$module", moduleId);

        using var reader = command.ExecuteReader();
        var students = new List<Student>();
        while (reader.Read())
        {
            students.Add(ReadStudent(reader));
        }
        return students;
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