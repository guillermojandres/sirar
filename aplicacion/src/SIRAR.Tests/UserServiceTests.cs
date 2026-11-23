using SIRAR.Core.Abstractions;
using SIRAR.Core.Entities;
using SIRAR.Core.Enums;
using SIRAR.Core.Exceptions;
using SIRAR.Core.Models;
using SIRAR.Core.Services;

namespace SIRAR.Tests;

public class UserServiceTests
{
    private sealed class MemoryUsers : IUserRepository
    {
        public List<User> Users { get; } =
        [
            new() { Id = 1, Username = "admin", Role = Roles.Administrator, PasswordHash = "x" },
            new() { Id = 2, Username = "coordinador", Role = Roles.Coordinator, PasswordHash = "x" }
        ];

        private static string? CarnetOf(User user) => user.StudentId is null ? null : user.Username;

        public Task<UserAccount?> GetByUsernameAsync(string username, CancellationToken c = default) =>
            Task.FromResult(Users.Where(u => u.Username == username)
                .Select(u => new UserAccount(u.Id, u.Username, u.PasswordHash, u.Role, u.StudentId, CarnetOf(u), u.Username, u.MustChangePassword))
                .FirstOrDefault());
        public Task<User?> GetByIdAsync(int id, CancellationToken c = default) => Task.FromResult(Users.FirstOrDefault(u => u.Id == id));
        public Task<UserPage> SearchAsync(UserQuery query, CancellationToken c = default) => Task.FromResult(new UserPage([], Users.Count, 1, 15));
        public Task<UserListItem?> GetItemAsync(int id, CancellationToken c = default) =>
            Task.FromResult(Users.Where(u => u.Id == id)
                .Select(u => new UserListItem(u.Id, u.Username, u.Role, u.StudentId, CarnetOf(u), u.Username, null, u.MustChangePassword))
                .FirstOrDefault());
        public Task<UserStats> GetStatsAsync(CancellationToken c = default) => Task.FromResult(new UserStats(Users.Count, 1, 1, 0));
        public Task<bool> UsernameExistsAsync(string username, int? excludeId, CancellationToken c = default) =>
            Task.FromResult(Users.Any(u => string.Equals(u.Username, username, StringComparison.OrdinalIgnoreCase) && u.Id != excludeId));
        public Task<bool> StudentLinkedAsync(int studentId, int? excludeId, CancellationToken c = default) =>
            Task.FromResult(Users.Any(u => u.StudentId == studentId && u.Id != excludeId));
        public Task<int> CountByRoleAsync(string role, CancellationToken c = default) => Task.FromResult(Users.Count(u => u.Role == role));
        public Task<int> AddAsync(User user, CancellationToken c = default)
        {
            user.Id = Users.Max(u => u.Id) + 1;
            Users.Add(user);
            return Task.FromResult(user.Id);
        }
        public Task UpdateAsync(User user, CancellationToken c = default) => Task.CompletedTask;
        public Task DeleteAsync(int id, CancellationToken c = default)
        {
            Users.RemoveAll(u => u.Id == id);
            return Task.CompletedTask;
        }
    }

    private sealed class PlainHasher : IPasswordVerifier
    {
        public bool Verify(string passwordHash, string password) => passwordHash == $"hash:{password}";
        public string Hash(string password) => $"hash:{password}";
    }

    private static (UserService Service, MemoryUsers Users) Build()
    {
        var users = new MemoryUsers();
        return (new UserService(users, new FakeStudents(), new PlainHasher()), users);
    }

    [Fact]
    public async Task Student_uses_carnet_as_username_and_temporary_password()
    {
        var (service, users) = Build();
        var created = await service.CreateAsync(new UserInput("ignorado", "estudiante", "240001", "Ignorada#1"));
        var user = users.Users.Last();
        Assert.Equal(Roles.Student, created.Role);
        Assert.Equal("240001", user.Username);
        Assert.Equal(1, user.StudentId);
        Assert.Equal("hash:240001", user.PasswordHash);
        Assert.True(user.MustChangePassword);
    }

    [Theory]
    [InlineData("corto1!")]
    [InlineData("solamenteletras")]
    [InlineData("1234567890")]
    [InlineData("Clave2026")]
    public async Task Rejects_weak_passwords(string password)
    {
        var (service, _) = Build();
        await Assert.ThrowsAsync<BusinessRuleException>(() => service.CreateAsync(new UserInput("nuevo", Roles.Coordinator, null, password)));
    }

    [Fact]
    public async Task Staff_password_from_admin_is_temporary()
    {
        var (service, users) = Build();
        await service.CreateAsync(new UserInput("coord.nuevo", Roles.Coordinator, null, "Clave#2026"));
        Assert.True(users.Users.Last().MustChangePassword);
    }

    [Fact]
    public async Task Rejects_duplicate_username_and_student_without_carnet()
    {
        var (service, _) = Build();
        await Assert.ThrowsAsync<ConflictException>(() => service.CreateAsync(new UserInput("ADMIN", Roles.Coordinator, null, "Clave#2026")));
        await Assert.ThrowsAsync<BusinessRuleException>(() => service.CreateAsync(new UserInput("sin.carnet", Roles.Student, null, null)));
    }

    [Fact]
    public async Task First_login_change_clears_temporary_flag()
    {
        var (service, users) = Build();
        var created = await service.CreateAsync(new UserInput("", Roles.Student, "240001", null));

        await Assert.ThrowsAsync<BusinessRuleException>(() => service.ChangePasswordAsync(created.Id, "otra", "Nueva#2026", "Nueva#2026"));
        await Assert.ThrowsAsync<BusinessRuleException>(() => service.ChangePasswordAsync(created.Id, "240001", "Nueva#2026", "Distinta#2026"));
        await Assert.ThrowsAsync<BusinessRuleException>(() => service.ChangePasswordAsync(created.Id, "240001", "Clave#240001", "Clave#240001"));

        var account = await service.ChangePasswordAsync(created.Id, "240001", "Nueva#2026", "Nueva#2026");
        Assert.False(account.MustChangePassword);
        Assert.Equal("hash:Nueva#2026", users.Users.Last().PasswordHash);
    }

    [Fact]
    public async Task Reset_returns_student_to_carnet_password()
    {
        var (service, users) = Build();
        var created = await service.CreateAsync(new UserInput("", Roles.Student, "240001", null));
        await service.ChangePasswordAsync(created.Id, "240001", "Nueva#2026", "Nueva#2026");

        await service.ResetPasswordAsync(created.Id, null);
        Assert.Equal("hash:240001", users.Users.Last().PasswordHash);
        Assert.True(users.Users.Last().MustChangePassword);
    }

    [Fact]
    public async Task Protects_self_and_last_administrator()
    {
        var (service, _) = Build();
        await Assert.ThrowsAsync<BusinessRuleException>(() => service.DeleteAsync(1, currentUserId: 1));
        await Assert.ThrowsAsync<BusinessRuleException>(() => service.DeleteAsync(1, currentUserId: 2));
        await Assert.ThrowsAsync<BusinessRuleException>(() => service.UpdateAsync(1, new UserInput("admin", Roles.Coordinator, null, null), currentUserId: 2));
        await service.DeleteAsync(2, currentUserId: 1);
    }
}
