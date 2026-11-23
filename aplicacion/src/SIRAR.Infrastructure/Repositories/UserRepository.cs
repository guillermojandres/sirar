using Microsoft.EntityFrameworkCore;
using SIRAR.Core.Abstractions;
using SIRAR.Core.Entities;
using SIRAR.Core.Enums;
using SIRAR.Core.Models;
using SIRAR.Infrastructure.Persistence;

namespace SIRAR.Infrastructure.Repositories;

public sealed class UserRepository(SirarDbContext db) : IUserRepository
{
    private sealed class UserRow
    {
        public int Id { get; init; }
        public string Username { get; init; } = string.Empty;
        public string Role { get; init; } = string.Empty;
        public int? StudentId { get; init; }
        public string? Carnet { get; init; }
        public string? FirstName { get; init; }
        public string? LastName { get; init; }
        public int? Cohort { get; init; }
        public bool MustChangePassword { get; init; }
    }

    public Task<UserAccount?> GetByUsernameAsync(string username, CancellationToken cancellationToken = default) =>
        (from u in db.Users.AsNoTracking()
         join s in db.Students on u.StudentId equals s.Id into students
         from s in students.DefaultIfEmpty()
         where u.Username == username
         select new UserAccount(
             u.Id,
             u.Username,
             u.PasswordHash,
             u.Role,
             u.StudentId,
             s != null ? s.Carnet : null,
             s != null ? s.FirstName + " " + s.LastName : u.Username,
             u.MustChangePassword))
        .FirstOrDefaultAsync(cancellationToken);

    public Task<User?> GetByIdAsync(int id, CancellationToken cancellationToken = default) =>
        db.Users.FirstOrDefaultAsync(u => u.Id == id, cancellationToken);

    public async Task<UserPage> SearchAsync(UserQuery query, CancellationToken cancellationToken = default)
    {
        var rows = Rows();
        if (query.Role is not null)
        {
            rows = rows.Where(r => r.Role == query.Role);
        }

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var pattern = $"%{query.Search.Trim()}%";
            rows = rows.Where(r =>
                EF.Functions.ILike(r.Username, pattern)
                || (r.Carnet != null && EF.Functions.ILike(r.Carnet, pattern))
                || (r.FirstName != null && EF.Functions.ILike(r.FirstName + " " + r.LastName, pattern)));
        }

        var total = await rows.CountAsync(cancellationToken);
        var page = await rows
            .OrderBy(r => r.Role == Roles.Administrator ? 0 : r.Role == Roles.Coordinator ? 1 : 2)
            .ThenBy(r => r.Username)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToArrayAsync(cancellationToken);

        return new UserPage(page.Select(ToItem).ToArray(), total, query.Page, query.PageSize);
    }

    public async Task<UserListItem?> GetItemAsync(int id, CancellationToken cancellationToken = default)
    {
        var row = await Rows().FirstOrDefaultAsync(r => r.Id == id, cancellationToken);
        return row is null ? null : ToItem(row);
    }

    public async Task<UserStats> GetStatsAsync(CancellationToken cancellationToken = default)
    {
        var counts = await db.Users.AsNoTracking()
            .GroupBy(u => u.Role)
            .Select(g => new { Role = g.Key, Count = g.Count() })
            .ToArrayAsync(cancellationToken);
        int Count(string role) => counts.FirstOrDefault(c => c.Role == role)?.Count ?? 0;
        return new UserStats(counts.Sum(c => c.Count), Count(Roles.Administrator), Count(Roles.Coordinator), Count(Roles.Student));
    }

    public Task<bool> UsernameExistsAsync(string username, int? excludeId, CancellationToken cancellationToken = default) =>
        db.Users.AnyAsync(u => u.Username.ToLower() == username.ToLower() && (excludeId == null || u.Id != excludeId), cancellationToken);

    public Task<bool> StudentLinkedAsync(int studentId, int? excludeId, CancellationToken cancellationToken = default) =>
        db.Users.AnyAsync(u => u.StudentId == studentId && (excludeId == null || u.Id != excludeId), cancellationToken);

    public Task<int> CountByRoleAsync(string role, CancellationToken cancellationToken = default) =>
        db.Users.CountAsync(u => u.Role == role, cancellationToken);

    public async Task<int> AddAsync(User user, CancellationToken cancellationToken = default)
    {
        db.Users.Add(user);
        await db.SaveChangesAsync(cancellationToken);
        return user.Id;
    }

    public async Task UpdateAsync(User user, CancellationToken cancellationToken = default)
    {
        db.Users.Update(user);
        await db.SaveChangesAsync(cancellationToken);
    }

    // unlink attended alerts
    public async Task DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await db.Alerts.Where(a => a.AttendedBy == id)
            .ExecuteUpdateAsync(setters => setters.SetProperty(a => a.AttendedBy, (int?)null), cancellationToken);
        await db.Users.Where(u => u.Id == id).ExecuteDeleteAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    private IQueryable<UserRow> Rows() =>
        from u in db.Users.AsNoTracking()
        join s in db.Students on u.StudentId equals s.Id into students
        from s in students.DefaultIfEmpty()
        select new UserRow
        {
            Id = u.Id,
            Username = u.Username,
            Role = u.Role,
            StudentId = u.StudentId,
            Carnet = s != null ? s.Carnet : null,
            FirstName = s != null ? s.FirstName : null,
            LastName = s != null ? s.LastName : null,
            Cohort = s != null ? (int?)s.Cohort : null,
            MustChangePassword = u.MustChangePassword
        };

    private static UserListItem ToItem(UserRow row) => new(
        row.Id,
        row.Username,
        row.Role,
        row.StudentId,
        row.Carnet,
        row.FirstName is null ? row.Username : $"{row.FirstName} {row.LastName}",
        row.Cohort,
        row.MustChangePassword);
}
