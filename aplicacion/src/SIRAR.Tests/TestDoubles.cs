using SIRAR.Core.Abstractions;
using SIRAR.Core.Entities;
using SIRAR.Core.Enums;
using SIRAR.Core.Models;

namespace SIRAR.Tests;

// in-memory repositories shared by rule and api tests
public sealed class FakeCurriculum : ICurriculumRepository
{
    public List<Module> Modules { get; } =
    [
        new() { Id = 1, Code = "COIDS0104", Name = "Lógica", Credits = 4, SuggestedCycle = 1 },
        new() { Id = 2, Code = "COIDS0604", Name = "Escritorio", Credits = 4, SuggestedCycle = 2 },
        new() { Id = 3, Code = "COIDS1104", Name = "POO", Credits = 4, SuggestedCycle = 3 },
        new() { Id = 4, Code = "COIDS1504", Name = "Estructuras", Credits = 4, SuggestedCycle = 4 }
    ];

    public List<Prerequisite> Prerequisites { get; } =
    [
        new() { ModuleId = 2, PrerequisiteId = 1 },
        new() { ModuleId = 3, PrerequisiteId = 2 },
        new() { ModuleId = 4, PrerequisiteId = 3 }
    ];

    public Task<Module[]> GetModulesAsync(CancellationToken c = default) => Task.FromResult(Modules.ToArray());
    public Task<Module?> GetModuleByCodeAsync(string code, CancellationToken c = default) => Task.FromResult(Modules.FirstOrDefault(m => m.Code == code));
    public Task<CurriculumEdge[]> GetEdgesAsync(CancellationToken c = default) =>
        Task.FromResult(Prerequisites.Select(p => new CurriculumEdge(Modules.First(m => m.Id == p.PrerequisiteId).Code, Modules.First(m => m.Id == p.ModuleId).Code)).ToArray());
    public Task<int> GetActivePlanIdAsync(CancellationToken c = default) => Task.FromResult(1);
    public Task<string[]> GetCareerCodesAsync(CancellationToken c = default) => Task.FromResult(new[] { "IDS" });
    public Task AddModuleAsync(Module module, CancellationToken c = default) { Modules.Add(module); return Task.CompletedTask; }
    public Task UpdateModuleAsync(Module module, CancellationToken c = default) => Task.CompletedTask;
    public Task<bool> DeleteModuleAsync(string code, CancellationToken c = default) => Task.FromResult(Modules.RemoveAll(m => m.Code == code) > 0);
    public Task<bool> IsModuleInUseAsync(string code, CancellationToken c = default) => Task.FromResult(false);
    public Task AddPrerequisiteAsync(int moduleId, int prerequisiteId, CancellationToken c = default) { Prerequisites.Add(new() { ModuleId = moduleId, PrerequisiteId = prerequisiteId }); return Task.CompletedTask; }
    public Task<bool> RemovePrerequisiteAsync(int moduleId, int prerequisiteId, CancellationToken c = default) => Task.FromResult(Prerequisites.RemoveAll(p => p.ModuleId == moduleId && p.PrerequisiteId == prerequisiteId) > 0);
}

public sealed class FakeStudents : IStudentRepository
{
    private static readonly Student Student = new() { Id = 1, Carnet = "240001", FirstName = "Ana", LastName = "López", Cohort = 2024 };

    public HistoryRecord[] History { get; set; } =
    [
        new(1, 1, "COIDS0104", "Lógica", 4, "2024-01", new DateOnly(2024, 1, 15), 8.5m, GradeStatus.Approved),
        new(1, 2, "COIDS0604", "Escritorio", 4, "2024-02", new DateOnly(2024, 7, 15), 5.0m, GradeStatus.Failed)
    ];

    public Task<Student?> GetByCarnetAsync(string carnet, CancellationToken c = default) => Task.FromResult<Student?>(carnet == Student.Carnet ? Student : null);
    public Task<Student?> GetByIdAsync(int id, CancellationToken c = default) => Task.FromResult<Student?>(Student);
    public Task<StudentSummary[]> GetSummariesAsync(CancellationToken c = default) => Task.FromResult(new[] { new StudentSummary(1, Student.Carnet, Student.FullName, Student.Cohort) });
    public Task<HistoryRecord[]> GetHistoryAsync(int studentId, CancellationToken c = default) => Task.FromResult(History);
    public Task<HistoryRecord[]> GetAllHistoryAsync(CancellationToken c = default) => Task.FromResult(History);
    public Task<string?> GetLatestCycleCodeAsync(CancellationToken c = default) => Task.FromResult<string?>("2025-01");
}

public sealed class FakeParameters : IParameterRepository
{
    public Task<SystemParameter[]> GetAllAsync(CancellationToken c = default) => Task.FromResult(Array.Empty<SystemParameter>());
    public Task UpdateAsync(string key, decimal value, CancellationToken c = default) => Task.CompletedTask;
}
