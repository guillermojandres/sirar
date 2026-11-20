using Microsoft.EntityFrameworkCore;
using SIRAR.Core.Abstractions;
using SIRAR.Core.Entities;
using SIRAR.Core.Models;
using SIRAR.Infrastructure.Persistence;

namespace SIRAR.Infrastructure.Repositories;

public sealed class CurriculumRepository(SirarDbContext db) : ICurriculumRepository
{
    public Task<Module[]> GetModulesAsync(CancellationToken cancellationToken = default) =>
        db.Modules.AsNoTracking()
            .OrderBy(m => m.SuggestedCycle).ThenBy(m => m.Code)
            .ToArrayAsync(cancellationToken);

    public Task<Module?> GetModuleByCodeAsync(string code, CancellationToken cancellationToken = default) =>
        db.Modules.FirstOrDefaultAsync(m => m.Code == code.ToUpper(), cancellationToken);

    public Task<CurriculumEdge[]> GetEdgesAsync(CancellationToken cancellationToken = default) =>
        (from p in db.Prerequisites.AsNoTracking()
         join prerequisite in db.Modules on p.PrerequisiteId equals prerequisite.Id
         join module in db.Modules on p.ModuleId equals module.Id
         orderby prerequisite.Code, module.Code
         select new CurriculumEdge(prerequisite.Code, module.Code))
        .ToArrayAsync(cancellationToken);

    public async Task<int> GetActivePlanIdAsync(CancellationToken cancellationToken = default)
    {
        var plan = await db.StudyPlans.AsNoTracking()
            .OrderByDescending(p => p.Status == "ACTIVO").ThenByDescending(p => p.StartYear)
            .FirstOrDefaultAsync(cancellationToken);
        return plan?.Id ?? throw new InvalidOperationException("No study plan registered.");
    }

    public Task<string[]> GetCareerCodesAsync(CancellationToken cancellationToken = default) =>
        db.Careers.AsNoTracking().Select(c => c.Code).ToArrayAsync(cancellationToken);

    public async Task AddModuleAsync(Module module, CancellationToken cancellationToken = default)
    {
        db.Modules.Add(module);
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateModuleAsync(Module module, CancellationToken cancellationToken = default)
    {
        db.Modules.Update(module);
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<bool> DeleteModuleAsync(string code, CancellationToken cancellationToken = default)
    {
        var module = await GetModuleByCodeAsync(code, cancellationToken);
        if (module is null)
        {
            return false;
        }

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await db.Prerequisites
            .Where(p => p.ModuleId == module.Id || p.PrerequisiteId == module.Id)
            .ExecuteDeleteAsync(cancellationToken);
        db.Modules.Remove(module);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return true;
    }

    public Task<bool> IsModuleInUseAsync(string code, CancellationToken cancellationToken = default) =>
        (from e in db.Enrollments
         join m in db.Modules on e.ModuleId equals m.Id
         where m.Code == code.ToUpper()
         select e.Id).AnyAsync(cancellationToken);

    public async Task AddPrerequisiteAsync(int moduleId, int prerequisiteId, CancellationToken cancellationToken = default)
    {
        db.Prerequisites.Add(new Prerequisite { ModuleId = moduleId, PrerequisiteId = prerequisiteId });
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<bool> RemovePrerequisiteAsync(int moduleId, int prerequisiteId, CancellationToken cancellationToken = default) =>
        await db.Prerequisites
            .Where(p => p.ModuleId == moduleId && p.PrerequisiteId == prerequisiteId)
            .ExecuteDeleteAsync(cancellationToken) > 0;
}
