using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using SIRAR.Core.Abstractions;
using SIRAR.Core.Services;
using SIRAR.Infrastructure.Etl;
using SIRAR.Infrastructure.NoSql;
using SIRAR.Infrastructure.Persistence;
using SIRAR.Infrastructure.Reports;
using SIRAR.Infrastructure.Repositories;
using SIRAR.Infrastructure.Security;
using SIRAR.Infrastructure.Seeding;

namespace SIRAR.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddSirarInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Postgres")
            ?? throw new InvalidOperationException("ConnectionStrings:Postgres is required.");

        // no kerberos in the container
        var builder = new NpgsqlConnectionStringBuilder(connectionString);
        if (!connectionString.Contains("GSS", StringComparison.OrdinalIgnoreCase))
        {
            builder.GssEncryptionMode = GssEncryptionMode.Disable;
        }

        services.AddDbContext<SirarDbContext>(options => options.UseNpgsql(builder.ConnectionString));
        services.AddScoped<SqlExecutor>();

        services.AddSingleton(configuration.GetSection("MongoDb").Get<MongoOptions>() ?? new MongoOptions());
        services.AddSingleton<MongoContext>();
        services.AddSingleton(configuration.GetSection("Etl").Get<EtlOptions>() ?? new EtlOptions());
        services.AddSingleton(configuration.GetSection("Seed").Get<SeedOptions>() ?? new SeedOptions());

        // data access
        services.AddScoped<ICurriculumRepository, CurriculumRepository>();
        services.AddScoped<IStudentRepository, StudentRepository>();
        services.AddScoped<IAlertRepository, AlertRepository>();
        services.AddScoped<IParameterRepository, ParameterRepository>();
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IAnalyticsRepository, AnalyticsRepository>();
        services.AddScoped<IActivityRepository, ActivityRepository>();
        services.AddScoped<IEtlService, EtlService>();
        services.AddScoped<IHistoricalGradeLoader, HistoricalGradeLoader>();
        services.AddScoped<IIngestionRepository, IngestionRepository>();
        services.AddSingleton<IPdfReportRenderer, QuestPdfReportRenderer>();
        services.AddScoped<IAuditRepository, AuditRepository>();
        services.AddScoped<IHealthProbe, HealthProbe>();
        services.AddSingleton<IPasswordVerifier, PasswordVerifier>();
        services.AddScoped<DatabaseInitializer>();

        // business layer
        services.AddSingleton<CurriculumGraphCache>();
        services.AddSingleton<AlertQueue>();
        services.AddSingleton<SimulationStore>();
        services.AddSingleton<StudentIndex>();
        services.AddScoped<CurriculumGraphService>();
        services.AddScoped<ParameterService>();
        services.AddScoped<AcademicPathService>();
        services.AddScoped<EnrollmentSimulatorService>();
        services.AddScoped<CurriculumAdminService>();
        services.AddScoped<AlertService>();
        services.AddScoped<AlertEngineService>();
        services.AddScoped<StudentDirectoryService>();
        services.AddScoped<AuthService>();
        services.AddScoped<IngestionService>();
        services.AddScoped<ReportService>();
        services.AddScoped<UserService>();

        return services;
    }
}
