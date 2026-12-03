namespace MarksTracker;

/// <summary>Sample data for trying the app out. Used only with --demo.</summary>
public static class DemoData
{
    public static void Load(MarksService service)
    {
        Do(service.RegisterModule("PRG101", "Programming 1"));
        Do(service.AddAssessment("PRG101", "Test 1", "20"));
        Do(service.AddAssessment("PRG101", "Assignment", "30"));
        Do(service.AddAssessment("PRG101", "Exam", "50"));

        Do(service.RegisterStudent("100000001", "Thandi Nkosi"));
        Do(service.RegisterStudent("100000002", "Sipho Dlamini"));
        Do(service.RegisterStudent("100000003", "Lerato Mokoena"));
        Do(service.RegisterStudent("100000004", "Nomsa Zulu"));

        Do(service.RecordMark("100000001", "PRG101", "Test 1", "75"));
        Do(service.RecordMark("100000001", "PRG101", "Assignment", "55.5"));
        Do(service.RecordMark("100000001", "PRG101", "Exam", "80"));

        Do(service.RecordMark("100000002", "PRG101", "Test 1", "40"));
        Do(service.RecordMark("100000002", "PRG101", "Assignment", "50"));
        Do(service.RecordMark("100000002", "PRG101", "Exam", "45"));

        Do(service.RecordMark("100000003", "PRG101", "Test 1", "90"));
        Do(service.RecordMark("100000003", "PRG101", "Assignment", "85"));

        // An assessment name that looks like a spreadsheet formula, to test the CSV protection.
        Do(service.RegisterModule("DBS201", "Databases 2"));
        Do(service.AddAssessment("DBS201", "=1+1, \"quoted\"", "100"));
        Do(service.RecordMark("100000001", "DBS201", "=1+1, \"quoted\"", "60"));
    }

    private static void Do(Result result)
    {
        if (!result.Success) throw new InvalidOperationException(result.Message);
    }
}