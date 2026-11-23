using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using SIRAR.Core.Entities;
using SIRAR.Core.Enums;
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

    // demo accounts: admin, coordinador and one user per student carnet
    private async Task EnsureDemoUsersAsync(CancellationToken cancellationToken)
    {
        var hash = PasswordVerifier.HashPassword(options.DemoPassword);
        var verifier = new PasswordVerifier();
        var staff = new[] { ("admin", Roles.Administrator), ("coordinador", Roles.Coordinator) };

        foreach (var (username, role) in staff)
        {
            var user = await db.Users.FirstOrDefaultAsync(u => u.Username == username, cancellationToken);
            if (user is null)
            {
                db.Users.Add(new User { Username = username, Role = role, PasswordHash = hash });
            }
            else if (!verifier.Verify(user.PasswordHash, options.DemoPassword))
            {
                user.PasswordHash = hash;
            }
        }

        var studentsWithUser = db.Users.Where(u => u.StudentId != null).Select(u => u.StudentId!.Value);
        var missing = await db.Students
            .Where(s => !studentsWithUser.Contains(s.Id))
            .Select(s => new { s.Id, s.Carnet })
            .ToListAsync(cancellationToken);
        var takenUsernames = await db.Users.Select(u => u.Username).ToListAsync(cancellationToken);

        foreach (var student in missing.Where(s => !takenUsernames.Contains(s.Carnet)))
        {
            db.Users.Add(new User { Username = student.Carnet, Role = Roles.Student, StudentId = student.Id, PasswordHash = hash });
        }

        // reset seed placeholder hashes (not identity v3)
        var legacy = await db.Users
            .Where(u => !u.PasswordHash.StartsWith(IdentityV3Prefix))
            .ToListAsync(cancellationToken);
        foreach (var user in legacy)
        {
            user.PasswordHash = hash;
        }

        var changes = await db.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Demo users ensured ({Changes} changes)", changes);
    }
}
