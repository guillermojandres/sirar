using Microsoft.EntityFrameworkCore;
using SIRAR.Core.Abstractions;
using SIRAR.Core.Entities;
using SIRAR.Core.Models;
using SIRAR.Infrastructure.Persistence;

namespace SIRAR.Infrastructure.Repositories;

public sealed class StudentRepository(SirarDbContext db) : IStudentRepository
{
    public Task<Student?> GetByCarnetAsync(string carnet, CancellationToken cancellationToken = default) =>
        db.Students.AsNoTracking().FirstOrDefaultAsync(s => s.Carnet == carnet.Trim(), cancellationToken);

    public Task<Student?> GetByIdAsync(int id, CancellationToken cancellationToken = default) =>
        db.Students.AsNoTracking().FirstOrDefaultAsync(s => s.Id == id, cancellationToken);

    public Task<StudentSummary[]> GetSummariesAsync(CancellationToken cancellationToken = default) =>
        db.Students.AsNoTracking()
            .OrderBy(s => s.Carnet)
            .Select(s => new StudentSummary(s.Id, s.Carnet, s.FirstName + " " + s.LastName, s.Cohort))
            .ToArrayAsync(cancellationToken);

    public Task<HistoryRecord[]> GetHistoryAsync(int studentId, CancellationToken cancellationToken = default) =>
        HistoryQuery(studentId).ToArrayAsync(cancellationToken);

    public Task<HistoryRecord[]> GetAllHistoryAsync(CancellationToken cancellationToken = default) =>
        HistoryQuery(null).ToArrayAsync(cancellationToken);

    public Task<string?> GetLatestCycleCodeAsync(CancellationToken cancellationToken = default) =>
        db.Cycles.AsNoTracking()
            .OrderByDescending(c => c.StartDate)
            .Select(c => c.Code)
            .FirstOrDefaultAsync(cancellationToken);

    private IQueryable<HistoryRecord> HistoryQuery(int? studentId) =>
        from e in db.Enrollments.AsNoTracking()
        where studentId == null || e.StudentId == studentId
        join g in db.Grades on e.Id equals g.EnrollmentId
        join m in db.Modules on e.ModuleId equals m.Id
        join c in db.Cycles on e.CycleId equals c.Id
        orderby c.StartDate, m.Code
        select new HistoryRecord(e.StudentId, m.Id, m.Code, m.Name, m.Credits, c.Code, c.StartDate, g.FinalGrade, g.Status);
}
