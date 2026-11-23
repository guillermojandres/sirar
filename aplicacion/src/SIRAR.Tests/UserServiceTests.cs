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

        public Task<UserAccount?> GetByUsernameAsync(string username, CancellationToken c = default) => Task.FromResult<UserAccount?>(null);
        public Task<User?> GetByIdAsync(int id, CancellationToken c = default) => Task.FromResult(Users.FirstOrDefault(u => u.Id == id));
        public Task<UserPage> SearchAsync(UserQuery query, CancellationToken c = default) => Task.FromResult(new UserPage([], Users.Count, 1, 15));
        public Task<UserListItem?> GetItemAsync(int id, CancellationToken c = default) =>
            Task.FromResult(Users.Where(u => u.Id == id).Select(u => new UserListItem(u.Id, u.Username, u.Role, u.StudentId, null, u.Username, null)).FirstOrDefault());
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
    public async Task Creates_student_linked_to_carnet_with_hashed_password()
    {
        var (service, users) = Build();
        var created = await service.CreateAsync(new UserInput("ana.lopez", "estudiante", "240001", "Clave2026"));
        Assert.Equal(Roles.Student, created.Role);
        Assert.Equal(1, users.Users.Last().StudentId);
        Assert.Equal("hash:Clave2026", users.Users.Last().PasswordHash);
    }

    [Theory]
    [InlineData("corto1")]
    [InlineData("solamenteletras")]
    [InlineData("1234567890")]
    public async Task Rejects_weak_passwords(string password)
    {
        var (service, _) = Build();
        await Assert.ThrowsAsync<BusinessRuleException>(() => service.CreateAsync(new UserInput("nuevo", Roles.Coordinator, null, password)));
    }

    [Fact]
    public async Task Rejects_duplicate_username_and_student_without_carnet()
    {
        var (service, _) = Build();
        await Assert.ThrowsAsync<ConflictException>(() => service.CreateAsync(new UserInput("ADMIN", Roles.Coordinator, null, "Clave2026")));
        await Assert.ThrowsAsync<BusinessRuleException>(() => service.CreateAsync(new UserInput("sin.carnet", Roles.Student, null, "Clave2026")));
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
