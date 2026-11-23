using Microsoft.EntityFrameworkCore;
using SIRAR.Core.Abstractions;
using SIRAR.Core.Entities;
using SIRAR.Core.Models;
using SIRAR.Infrastructure.Persistence;

namespace SIRAR.Infrastructure.Repositories;

public sealed class ParameterRepository(SirarDbContext db) : IParameterRepository
{
    public Task<SystemParameter[]> GetAllAsync(CancellationToken cancellationToken = default) =>
        db.Parameters.AsNoTracking().OrderBy(p => p.Key).ToArrayAsync(cancellationToken);

    public Task UpdateAsync(string key, decimal value, CancellationToken cancellationToken = default) =>
        db.Parameters
            .Where(p => p.Key == key)
            .ExecuteUpdateAsync(setters => setters.SetProperty(p => p.Value, value), cancellationToken);
}

public sealed class AuditRepository(SirarDbContext db) : IAuditRepository
{
    public async Task AddAsync(AccessAudit audit, CancellationToken cancellationToken = default)
    {
        db.AccessAudits.Add(audit);
        await db.SaveChangesAsync(cancellationToken);
    }
}

public sealed class IngestionRepository(SirarDbContext db) : IIngestionRepository
{
    public async Task<int> AddAsync(IngestionLog log, CancellationToken cancellationToken = default)
    {
        db.IngestionLogs.Add(log);
        await db.SaveChangesAsync(cancellationToken);
        return log.Id;
    }

    public Task<IngestionLog?> GetByIdAsync(int id, CancellationToken cancellationToken = default) =>
        db.IngestionLogs.AsNoTracking().FirstOrDefaultAsync(l => l.Id == id, cancellationToken);

    public Task<IngestionLog[]> GetRecentAsync(int take, CancellationToken cancellationToken = default) =>
        db.IngestionLogs.AsNoTracking().OrderByDescending(l => l.CreatedAt).Take(take).ToArrayAsync(cancellationToken);
}
