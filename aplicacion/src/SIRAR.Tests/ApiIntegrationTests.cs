using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using SIRAR.Core.Abstractions;
using SIRAR.Core.Entities;
using SIRAR.Core.Enums;
using SIRAR.Core.Models;

namespace SIRAR.Tests;

// http pipeline
public class ApiIntegrationTests : IClassFixture<ApiIntegrationTests.SirarFactory>
{
    public sealed class SirarFactory : WebApplicationFactory<Program>
    {
        public FakeCurriculum Curriculum { get; } = new();

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Testing");
            builder.UseSetting("Jwt:Key", "integration-test-key-0123456789-abcdefghij");
            builder.UseSetting("Seed:ApplyExtensions", "false");
            builder.UseSetting("Seed:DemoUsers", "false");
            builder.UseSetting("MongoDb:ConnectionString", "");
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<ICurriculumRepository>();
                services.RemoveAll<IStudentRepository>();
                services.RemoveAll<IParameterRepository>();
                services.RemoveAll<IUserRepository>();
                services.RemoveAll<IPasswordVerifier>();
                services.RemoveAll<IAuditRepository>();
                services.AddSingleton<ICurriculumRepository>(Curriculum);
                services.AddSingleton<IStudentRepository, FakeStudents>();
                services.AddSingleton<IParameterRepository, FakeParameters>();
                services.AddSingleton<IUserRepository, FakeUsers>();
                services.AddSingleton<IPasswordVerifier, AcceptAllPasswords>();
                services.AddSingleton<IAuditRepository, NoAudit>();
            });
        }
    }

    private readonly SirarFactory factory;

    public ApiIntegrationTests(SirarFactory factory)
    {
        this.factory = factory;
    }

    private async Task<HttpClient> ClientForAsync(string username)
    {
        var client = factory.CreateClient();
        var response = await client.PostAsJsonAsync("/api/auth/token", new { usuario = username, contrasena = "x" });
        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", body.GetProperty("token").GetString());
        return client;
    }

    [Fact]
    public async Task R3_api_rejects_cycle_with_422_and_accepts_valid_edge()
    {
        var admin = await ClientForAsync("admin");

        var cycle = await admin.PostAsJsonAsync("/api/prerrequisitos", new { modulo = "COIDS0104", prerrequisito = "COIDS1504" });
        Assert.Equal(HttpStatusCode.UnprocessableEntity, cycle.StatusCode);
        var problem = await cycle.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("R3", problem.GetProperty("rule").GetString());

        var valid = await admin.PostAsJsonAsync("/api/prerrequisitos", new { modulo = "COIDS1504", prerrequisito = "COIDS0104" });
        Assert.Equal(HttpStatusCode.Created, valid.StatusCode);
        await admin.DeleteAsync("/api/prerrequisitos?modulo=COIDS1504&prerrequisito=COIDS0104");
    }

    [Fact]
    public async Task R3_api_requires_admin_role()
    {
        var student = await ClientForAsync("240001");
        var response = await student.PostAsJsonAsync("/api/prerrequisitos", new { modulo = "COIDS1504", prerrequisito = "COIDS0104" });
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task R1_api_simulator_blocks_missing_prerequisite_and_allows_valid_module()
    {
        var student = await ClientForAsync("240001");
        await student.DeleteAsync("/api/simulador");

        var blocked = await student.PostAsJsonAsync("/api/simulador/agregar", new { codigo = "COIDS1104" });
        Assert.Equal(HttpStatusCode.UnprocessableEntity, blocked.StatusCode);

        var allowed = await student.PostAsJsonAsync("/api/simulador/agregar", new { codigo = "COIDS0604" });
        Assert.Equal(HttpStatusCode.OK, allowed.StatusCode);

        var available = await student.GetFromJsonAsync<JsonElement>("/api/estudiantes/240001/modulos-disponibles");
        Assert.Contains(available.EnumerateArray(), m => m.GetProperty("code").GetString() == "COIDS0604");
    }

    [Fact]
    public async Task Student_cannot_read_another_student_and_anonymous_is_rejected()
    {
        var student = await ClientForAsync("240001");
        var other = await student.GetAsync("/api/estudiantes/999999/avance");
        Assert.Equal(HttpStatusCode.Forbidden, other.StatusCode);

        var anonymous = await factory.CreateClient().GetAsync("/api/estudiantes/240001/avance");
        Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);
    }

    [Fact]
    public async Task Temporary_password_account_gets_no_token()
    {
        var response = await factory.CreateClient().PostAsJsonAsync("/api/auth/token", new { usuario = "temporal", contrasena = "x" });
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    private sealed class FakeUsers : IUserRepository
    {
        public Task<UserAccount?> GetByUsernameAsync(string username, CancellationToken cancellationToken = default) =>
            Task.FromResult<UserAccount?>(username switch
            {
                "admin" => new UserAccount(1, "admin", "hash", Roles.Administrator, null, null, "Admin"),
                "240001" => new UserAccount(2, "240001", "hash", Roles.Student, 1, "240001", "Ana López"),
                "temporal" => new UserAccount(3, "temporal", "hash", Roles.Student, 1, "240001", "Ana López", MustChangePassword: true),
                _ => null
            });

        public Task<User?> GetByIdAsync(int id, CancellationToken cancellationToken = default) => Task.FromResult<User?>(null);
        public Task<UserPage> SearchAsync(UserQuery query, CancellationToken cancellationToken = default) => Task.FromResult(new UserPage([], 0, 1, 15));
        public Task<UserListItem?> GetItemAsync(int id, CancellationToken cancellationToken = default) => Task.FromResult<UserListItem?>(null);
        public Task<UserStats> GetStatsAsync(CancellationToken cancellationToken = default) => Task.FromResult(new UserStats(2, 1, 0, 1));
        public Task<bool> UsernameExistsAsync(string username, int? excludeId, CancellationToken cancellationToken = default) => Task.FromResult(false);
        public Task<bool> StudentLinkedAsync(int studentId, int? excludeId, CancellationToken cancellationToken = default) => Task.FromResult(false);
        public Task<int> CountByRoleAsync(string role, CancellationToken cancellationToken = default) => Task.FromResult(1);
        public Task<int> AddAsync(User user, CancellationToken cancellationToken = default) => Task.FromResult(3);
        public Task UpdateAsync(User user, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task DeleteAsync(int id, CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class AcceptAllPasswords : IPasswordVerifier
    {
        public bool Verify(string passwordHash, string password) => true;

        public string Hash(string password) => "hash";
    }

    private sealed class NoAudit : IAuditRepository
    {
        public Task AddAsync(AccessAudit audit, CancellationToken cancellationToken = default) => Task.CompletedTask;
    }
}
