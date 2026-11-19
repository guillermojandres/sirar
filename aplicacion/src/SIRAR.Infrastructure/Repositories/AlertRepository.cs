using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using SIRAR.Core.Abstractions;
using SIRAR.Core.Entities;
using SIRAR.Core.Enums;
using SIRAR.Core.Models;
using SIRAR.Infrastructure.Persistence;

namespace SIRAR.Infrastructure.Repositories;

public sealed class AlertRepository(SirarDbContext db) : IAlertRepository
{
    public Task<AlertView[]> GetAsync(string? status, CancellationToken cancellationToken = default) =>
        ViewQuery(a => status == null || a.Status == status).ToArrayAsync(cancellationToken);

    public Task<AlertView[]> GetByStudentAsync(int studentId, CancellationToken cancellationToken = default) =>
        ViewQuery(a => a.StudentId == studentId).ToArrayAsync(cancellationToken);

    public Task<AlertView?> GetByIdAsync(int id, CancellationToken cancellationToken = default) =>
        ViewQuery(a => a.Id == id).FirstOrDefaultAsync(cancellationToken);

    public Task<Alert[]> GetPendingEntitiesAsync(CancellationToken cancellationToken = default) =>
        db.Alerts.Where(a => a.Status == AlertStatus.Pending).ToArrayAsync(cancellationToken);

    // updated and cleared alerts are tracked entities
    public async Task SaveAsync(Alert[] created, Alert[] updated, Alert[] cleared, CancellationToken cancellationToken = default)
    {
        db.Alerts.AddRange(created);
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<bool> AttendAsync(int id, int? userId, string? notes, CancellationToken cancellationToken = default) =>
        await db.Alerts
            .Where(a => a.Id == id && a.Status == AlertStatus.Pending)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(a => a.Status, AlertStatus.Attended)
                .SetProperty(a => a.AttendedAt, DateTime.Now)
                .SetProperty(a => a.AttendedBy, userId)
                .SetProperty(a => a.Notes, notes), cancellationToken) > 0;

    private IQueryable<AlertView> ViewQuery(Expression<Func<Alert, bool>> filter) =>
        from a in db.Alerts.AsNoTracking().Where(filter)
        join s in db.Students on a.StudentId equals s.Id
        orderby a.CreatedAt descending
        select new AlertView(
            a.Id,
            s.Id,
            s.Carnet,
            s.FirstName + " " + s.LastName,
            s.Cohort,
            a.AlertType,
            a.RiskLevel,
            a.Detail,
            a.CreatedAt,
            a.Status ?? AlertStatus.Pending,
            a.AttendedAt,
            a.Notes);
}
