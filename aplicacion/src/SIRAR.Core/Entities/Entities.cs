namespace SIRAR.Core.Entities;

public class Career
{
    public int Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
}

public class StudyPlan
{
    public int Id { get; set; }
    public int CareerId { get; set; }
    public int StartYear { get; set; }
    public string? Status { get; set; }
}

public class AcademicCycle
{
    public int Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
}

public class Student
{
    public int Id { get; set; }
    public string Carnet { get; set; } = string.Empty;
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public int CareerId { get; set; }
    public int Cohort { get; set; }

    public string FullName => $"{FirstName} {LastName}";
}

public class Module
{
    public int Id { get; set; }
    public int PlanId { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public int Credits { get; set; }
    public int SuggestedCycle { get; set; }
}

public class Prerequisite
{
    public int ModuleId { get; set; }
    public int PrerequisiteId { get; set; }
}

public class Enrollment
{
    public int Id { get; set; }
    public int StudentId { get; set; }
    public int ModuleId { get; set; }
    public int CycleId { get; set; }
    public DateOnly EnrollmentDate { get; set; }
}

public class Grade
{
    public int Id { get; set; }
    public int EnrollmentId { get; set; }
    public decimal? FinalGrade { get; set; }
    public string Status { get; set; } = string.Empty;
}

public class User
{
    public int Id { get; set; }
    public int? StudentId { get; set; }
    public string Username { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public bool MustChangePassword { get; set; }
}

public class Alert
{
    public int Id { get; set; }
    public int StudentId { get; set; }
    public string AlertType { get; set; } = string.Empty;
    public string RiskLevel { get; set; } = string.Empty;
    public DateTime? CreatedAt { get; set; }
    public string? Status { get; set; }
    public string? Detail { get; set; }
    public int? ActiveRules { get; set; }
    public DateTime? AttendedAt { get; set; }
    public int? AttendedBy { get; set; }
    public string? Notes { get; set; }
}

public class SystemParameter
{
    public string Key { get; set; } = string.Empty;
    public decimal Value { get; set; }
    public string? Description { get; set; }
}

public class AccessAudit
{
    public long Id { get; set; }
    public string? Username { get; set; }
    public string Action { get; set; } = string.Empty;
    public string Path { get; set; } = string.Empty;
    public string? IpAddress { get; set; }
    public int StatusCode { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class IngestionLog
{
    public int Id { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string? Username { get; set; }
    public DateTime CreatedAt { get; set; }
    public int TotalRows { get; set; }
    public int LoadedRows { get; set; }
    public int RejectedRows { get; set; }
    public int TotalFacts { get; set; }
    public long Milliseconds { get; set; }
    public string? RejectionsJson { get; set; }
}
