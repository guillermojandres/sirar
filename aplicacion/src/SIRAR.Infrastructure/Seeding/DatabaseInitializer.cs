using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using SIRAR.Core.Entities;
using SIRAR.Core.Enums;
using SIRAR.Core.Services;
using SIRAR.Infrastructure.Persistence;
using SIRAR.Infrastructure.Security;

namespace SIRAR.Infrastructure.Seeding;

public sealed class SeedOptions
{
    public bool ApplyExtensions { get; set; } = true;
    public bool DemoUsers { get; set; } = true;
    public string DemoPassword { get; set; } = "Sirar2026!";
}

public sealed class DatabaseInitializer(SirarDbContext db, SeedOptions options, ILogger<DatabaseInitializer> logger)
{
    private const string IdentityV3Prefix = "AQAAAA";

    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        if (options.ApplyExtensions)
        {
            await ApplyExtensionsAsync(cancellationToken);
        }

        if (options.DemoUsers)
        {
            await EnsureDemoUsersAsync(cancellationToken);
        }
    }

    private async Task ApplyExtensionsAsync(CancellationToken cancellationToken)
    {
        var assembly = typeof(DatabaseInitializer).Assembly;
        var resource = assembly.GetManifestResourceNames().First(n => n.EndsWith("07_app_extensions.sql", StringComparison.Ordinal));
        await using var stream = assembly.GetManifestResourceStream(resource)!;
        using var reader = new StreamReader(stream);
        var script = await reader.ReadToEndAsync(cancellationToken);
        await db.Database.ExecuteSqlRawAsync(script, cancellationToken);
        logger.LogInformation("App extensions applied");
    }

    // create only, never reset
    private async Task EnsureDemoUsersAsync(CancellationToken cancellationToken)
    {
        var staffHash = PasswordVerifier.HashPassword(options.DemoPassword);
        var staff = new[] { ("admin", Roles.Administrator), ("coordinador", Roles.Coordinator) };
        foreach (var (username, role) in staff)
        {
            if (!await db.Users.AnyAsync(u => u.Username == username, cancellationToken))
            {
                db.Users.Add(new User { Username = username, Role = role, PasswordHash = staffHash });
            }
        }

        var studentsWithUser = db.Users.Where(u => u.StudentId != null).Select(u => u.StudentId!.Value);
        var takenUsernames = await db.Users.Select(u => u.Username).ToListAsync(cancellationToken);
        var missing = (await db.Students
                .Where(s => !studentsWithUser.Contains(s.Id))
                .Select(s => new { s.Id, s.Carnet })
                .ToListAsync(cancellationToken))
            .Where(s => !takenUsernames.Contains(s.Carnet))
            .ToArray();
        var hashes = new string[missing.Length];
        Parallel.For(0, missing.Length, i => hashes[i] = PasswordVerifier.HashPassword(UserService.TemporaryPassword(missing[i].Carnet)));
        for (var i = 0; i < missing.Length; i++)
        {
            db.Users.Add(new User
            {
                Username = missing[i].Carnet,
                Role = Roles.Student,
                StudentId = missing[i].Id,
                PasswordHash = hashes[i],
                MustChangePassword = true
            });
        }

        // seed placeholder hashes
        var legacy = await (from u in db.Users
                            join s in db.Students on u.StudentId equals s.Id into students
                            from s in students.DefaultIfEmpty()
                            where !u.PasswordHash.StartsWith(IdentityV3Prefix)
                            select new { User = u, Carnet = s != null ? s.Carnet : null })
            .ToListAsync(cancellationToken);
        foreach (var row in legacy)
        {
            row.User.PasswordHash = row.Carnet is null ? staffHash : PasswordVerifier.HashPassword(UserService.TemporaryPassword(row.Carnet));
            row.User.MustChangePassword = row.Carnet is not null;
        }

        var changes = await db.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Demo users ensured ({Changes} changes)", changes);
    }
}
