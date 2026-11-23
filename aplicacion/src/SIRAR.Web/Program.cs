using System.Reflection;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.OpenApi;
using SIRAR.Core.Abstractions;
using SIRAR.Infrastructure;
using SIRAR.Infrastructure.Seeding;
using SIRAR.Web.Filters;
using SIRAR.Web.Infrastructure;
using SIRAR.Web.Security;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSirarInfrastructure(builder.Configuration);
builder.Services.AddSirarSecurity(builder.Configuration);

builder.Services
    .AddControllersWithViews(options => options.Filters.Add<PasswordChangeFilter>())
    .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "SIRAR API",
        Version = "v1",
        Description = "Sistema de Ruta Académica y Alerta de Rezago - ITCA-FEPADE"
    });
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        Description = "Obtenga el token en POST /api/auth/token"
    });
    options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
    {
        [new OpenApiSecuritySchemeReference("Bearer", document)] = []
    });
    options.DocInclusionPredicate((_, description) => description.RelativePath?.StartsWith("api/") == true);
    var xml = Path.Combine(AppContext.BaseDirectory, $"{Assembly.GetExecutingAssembly().GetName().Name}.xml");
    if (File.Exists(xml)) options.IncludeXmlComments(xml);
});

builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.KnownIPNetworks.Clear();
    options.KnownProxies.Clear();
});

var app = builder.Build();

// schema and demo users
for (var attempt = 1; attempt <= 10; attempt++)
{
    using var scope = app.Services.CreateScope();
    try
    {
        await scope.ServiceProvider.GetRequiredService<DatabaseInitializer>().InitializeAsync();
        break;
    }
    catch (Exception exception) when (attempt < 10)
    {
        app.Logger.LogWarning("Database initialization attempt {Attempt} failed: {Message}", attempt, exception.Message);
        await Task.Delay(TimeSpan.FromSeconds(3));
    }
    catch (Exception exception)
    {
        app.Logger.LogError(exception, "Database initialization failed");
    }
}

app.UseForwardedHeaders();
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/error");
}

app.UseStatusCodePagesWithReExecute("/error/{0}");
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();
app.UseMiddleware<AuditMiddleware>();

app.UseSwagger();
app.UseSwaggerUI(options =>
{
    options.SwaggerEndpoint("/swagger/v1/swagger.json", "SIRAR API v1");
    options.DocumentTitle = "SIRAR API";
});

app.MapGet("/health", async (IHealthProbe probe) =>
{
    var status = await probe.CheckAsync();
    return status.Postgres ? Results.Ok(status) : Results.Json(status, statusCode: StatusCodes.Status503ServiceUnavailable);
}).AllowAnonymous();

app.MapStaticAssets();
app.MapControllers();
app.MapControllerRoute(name: "default", pattern: "{controller=Home}/{action=Index}/{id?}").WithStaticAssets();

app.Run();

public partial class Program;
