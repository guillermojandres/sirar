using SIRAR.Core.Entities;
using SIRAR.Core.Models;

namespace SIRAR.Core.Abstractions;

public interface ICurriculumRepository
{
    Task<Module[]> GetModulesAsync(CancellationToken cancellationToken = default);
    Task<Module?> GetModuleByCodeAsync(string code, CancellationToken cancellationToken = default);
    Task<CurriculumEdge[]> GetEdgesAsync(CancellationToken cancellationToken = default);
    Task<int> GetActivePlanIdAsync(CancellationToken cancellationToken = default);
    Task<string[]> GetCareerCodesAsync(CancellationToken cancellationToken = default);
    Task AddModuleAsync(Module module, CancellationToken cancellationToken = default);
    Task UpdateModuleAsync(Module module, CancellationToken cancellationToken = default);
    Task<bool> DeleteModuleAsync(string code, CancellationToken cancellationToken = default);
    Task<bool> IsModuleInUseAsync(string code, CancellationToken cancellationToken = default);
    Task AddPrerequisiteAsync(int moduleId, int prerequisiteId, CancellationToken cancellationToken = default);
    Task<bool> RemovePrerequisiteAsync(int moduleId, int prerequisiteId, CancellationToken cancellationToken = default);
}

public interface IStudentRepository
{
    Task<Student?> GetByCarnetAsync(string carnet, CancellationToken cancellationToken = default);
    Task<Student?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<StudentSummary[]> GetSummariesAsync(CancellationToken cancellationToken = default);
    Task<HistoryRecord[]> GetHistoryAsync(int studentId, CancellationToken cancellationToken = default);
    Task<HistoryRecord[]> GetAllHistoryAsync(CancellationToken cancellationToken = default);
    Task<string?> GetLatestCycleCodeAsync(CancellationToken cancellationToken = default);
}

public interface IAlertRepository
{
    Task<AlertView[]> GetAsync(string? status, CancellationToken cancellationToken = default);
    Task<AlertView[]> GetByStudentAsync(int studentId, CancellationToken cancellationToken = default);
    Task<AlertView?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<Alert[]> GetPendingEntitiesAsync(CancellationToken cancellationToken = default);
    Task SaveAsync(Alert[] created, Alert[] updated, Alert[] cleared, CancellationToken cancellationToken = default);
    Task<bool> AttendAsync(int id, int? userId, string? notes, CancellationToken cancellationToken = default);
}

public interface IParameterRepository
{
    Task<SystemParameter[]> GetAllAsync(CancellationToken cancellationToken = default);
    Task UpdateAsync(string key, decimal value, CancellationToken cancellationToken = default);
}

public interface IUserRepository
{
    Task<UserAccount?> GetByUsernameAsync(string username, CancellationToken cancellationToken = default);
    Task<User?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<UserPage> SearchAsync(UserQuery query, CancellationToken cancellationToken = default);
    Task<UserListItem?> GetItemAsync(int id, CancellationToken cancellationToken = default);
    Task<UserStats> GetStatsAsync(CancellationToken cancellationToken = default);
    Task<bool> UsernameExistsAsync(string username, int? excludeId, CancellationToken cancellationToken = default);
    Task<bool> StudentLinkedAsync(int studentId, int? excludeId, CancellationToken cancellationToken = default);
    Task<int> CountByRoleAsync(string role, CancellationToken cancellationToken = default);
    Task<int> AddAsync(User user, CancellationToken cancellationToken = default);
    Task UpdateAsync(User user, CancellationToken cancellationToken = default);
    Task DeleteAsync(int id, CancellationToken cancellationToken = default);
}

public interface IPasswordVerifier
{
    bool Verify(string passwordHash, string password);
    string Hash(string password);
}

public interface IActivityRepository
{
    Task<WeeklyActivity[]> GetWeeklyActivityAsync(int weeks, CancellationToken cancellationToken = default);
    Task<WeeklyActivity[]> GetWeeklyActivityByStudentAsync(int studentId, int weeks, CancellationToken cancellationToken = default);
    Task<ModuleActivity[]> GetModuleActivityAsync(CancellationToken cancellationToken = default);
}

public interface IAnalyticsRepository
{
    Task<ApprovalRateRow[]> GetApprovalRatesAsync(CancellationToken cancellationToken = default);
    Task<CohortAverageRow[]> GetCohortAveragesAsync(CancellationToken cancellationToken = default);
    Task<BottleneckRow[]> GetBottlenecksAsync(decimal minFailureRate, int minDependents, CancellationToken cancellationToken = default);
    Task<DashboardKpis> GetKpisAsync(CancellationToken cancellationToken = default);
}

public interface IEtlService
{
    Task<EtlResult> RunAsync(CancellationToken cancellationToken = default);
}

public interface IHistoricalGradeLoader
{
    Task<HistoricalLoadResult> LoadAsync(HistoricalGradeRow[] rows, CancellationToken cancellationToken = default);
}

public interface IIngestionRepository
{
    Task<int> AddAsync(IngestionLog log, CancellationToken cancellationToken = default);
    Task<IngestionLog?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<IngestionLog[]> GetRecentAsync(int take, CancellationToken cancellationToken = default);
}

public interface IAuditRepository
{
    Task AddAsync(AccessAudit audit, CancellationToken cancellationToken = default);
}

public sealed record HealthStatus(bool Postgres, bool MongoDb, string? Detail);

public interface IHealthProbe
{
    Task<HealthStatus> CheckAsync(CancellationToken cancellationToken = default);
}

public interface IPdfReportRenderer
{
    byte[] Render(IndicatorsReport report);
    byte[] Render(StudentRecordReport report);
    byte[] Render(AlertsReport report);
    byte[] Render(IngestionReport report);
    byte[] Render(BenchmarkReport report);
}
