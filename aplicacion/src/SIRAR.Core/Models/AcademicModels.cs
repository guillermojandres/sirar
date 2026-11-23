using SIRAR.Core.Enums;
using SIRAR.Core.Structures;

namespace SIRAR.Core.Models;

public sealed record HistoryRecord(
    int StudentId,
    int ModuleId,
    string ModuleCode,
    string ModuleName,
    int Credits,
    string CycleCode,
    DateOnly CycleStart,
    decimal? FinalGrade,
    string Status);

public sealed record ModuleStatus(
    string Code,
    string Name,
    int Credits,
    int SuggestedCycle,
    ModuleState State,
    decimal? LastGrade,
    string[] Prerequisites,
    string[] MissingPrerequisites,
    int Dependents);

public sealed record StudentProgress(
    int StudentId,
    string Carnet,
    string FullName,
    int Cohort,
    int CurrentCycle,
    int TotalModules,
    int ApprovedModules,
    int InProgressModules,
    int FailedModules,
    int ApprovedCredits,
    decimal CareerProgress,
    int ExpectedModules,
    decimal ExpectedProgress,
    decimal? Average,
    CriticalPath CriticalPath);

public sealed record CurriculumEdge(string From, string To);

public sealed record CurriculumMap(StudentProgress Progress, ModuleStatus[] Modules, CurriculumEdge[] Edges);

public sealed record SimulationStep(string Code, string Name, int Credits);

public sealed record SimulationResult(
    bool IsValid,
    string Message,
    SimulationStep[] Steps,
    int TotalCredits,
    string[] Errors);

public sealed record StudentSummary(int Id, string Carnet, string FullName, int Cohort);

public sealed record UserAccount(int Id, string Username, string PasswordHash, string Role, int? StudentId, string? Carnet, string DisplayName, bool MustChangePassword = false);

public sealed record ModulePrerequisites(string Code, string Name, string[] Direct, string[] FullChain, string[] Dependents);
