namespace SIRAR.Core.Models;

public sealed record AlertView(
    int Id,
    int StudentId,
    string Carnet,
    string StudentName,
    int Cohort,
    string AlertType,
    string RiskLevel,
    string? Detail,
    DateTime? CreatedAt,
    string Status,
    DateTime? AttendedAt,
    string? Notes);

public sealed record StudentRisk(
    int StudentId,
    string Carnet,
    string FullName,
    int Cohort,
    string[] Rules,
    string RiskLevel,
    double Score,
    string Detail);

public sealed record AlertGenerationResult(int Evaluated, int Generated, int Medium, int High, int Cleared, long Milliseconds);

public sealed record WeeklyActivity(int StudentId, DateTime WeekStart, int Minutes, int Events);

public sealed record ModuleActivity(string ModuleKey, int Events, int Minutes, double AverageMinutes);
