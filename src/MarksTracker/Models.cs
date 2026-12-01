namespace MarksTracker;

public record Student(int Id, string StudentNumber, string FullName);

public record Module(int Id, string Code, string Name);

public record Assessment(int Id, int ModuleId, string Name, decimal Weight);