using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using SIRAR.Core.Enums;
using SIRAR.Core.Models;

namespace SIRAR.Web.Security;

public sealed class JwtOptions
{
    public string Key { get; set; } = string.Empty;
    public string Issuer { get; set; } = "sirar";
    public string Audience { get; set; } = "sirar-api";
    public int ExpirationHours { get; set; } = 8;
}

public static class SirarClaims
{
    public const string Carnet = "carnet";
    public const string DisplayName = "display_name";
    public const string MustChangePassword = "must_change_password";
}

public static class Policies
{
    public const string Student = "StudentOnly";
    public const string Staff = "Staff";
    public const string Admin = "AdminOnly";
    public const string Coordinator = "CoordinatorOnly";
}

public static class SecuritySetup
{
    private const string SmartScheme = "Smart";

    public static IServiceCollection AddSirarSecurity(this IServiceCollection services, IConfiguration configuration)
    {
        var jwt = configuration.GetSection("Jwt").Get<JwtOptions>() ?? new JwtOptions();
        if (jwt.Key.Length < 32)
        {
            throw new InvalidOperationException("Jwt:Key must be at least 32 characters.");
        }

        services.AddSingleton(jwt);
        services.AddSingleton<TokenService>();

        services.AddAuthentication(options =>
            {
                options.DefaultScheme = SmartScheme;
                options.DefaultChallengeScheme = SmartScheme;
            })
            // jwt or cookie
            .AddPolicyScheme(SmartScheme, SmartScheme, options =>
            {
                options.ForwardDefaultSelector = context =>
                    context.Request.Headers.Authorization.ToString().StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase)
                        ? JwtBearerDefaults.AuthenticationScheme
                        : CookieAuthenticationDefaults.AuthenticationScheme;
            })
            .AddCookie(options =>
            {
                options.LoginPath = "/cuenta/login";
                options.AccessDeniedPath = "/cuenta/denegado";
                options.Cookie.Name = "sirar.auth";
                options.Cookie.HttpOnly = true;
                options.Cookie.SameSite = SameSiteMode.Lax;
                options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
                options.ExpireTimeSpan = TimeSpan.FromHours(jwt.ExpirationHours);
                options.SlidingExpiration = true;
                options.Events.OnRedirectToLogin = context => ApiAwareRedirect(context.HttpContext, context.RedirectUri, StatusCodes.Status401Unauthorized);
                options.Events.OnRedirectToAccessDenied = context => ApiAwareRedirect(context.HttpContext, context.RedirectUri, StatusCodes.Status403Forbidden);
            })
            .AddJwtBearer(options =>
            {
                options.MapInboundClaims = false;
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = jwt.Issuer,
                    ValidateAudience = true,
                    ValidAudience = jwt.Audience,
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Key)),
                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.FromMinutes(1),
                    NameClaimType = ClaimTypes.Name,
                    RoleClaimType = ClaimTypes.Role
                };
            });

        services.AddAuthorizationBuilder()
            .AddPolicy(Policies.Student, policy => policy.RequireRole(Roles.Student))
            .AddPolicy(Policies.Staff, policy => policy.RequireRole(Roles.Coordinator, Roles.Administrator))
            .AddPolicy(Policies.Coordinator, policy => policy.RequireRole(Roles.Coordinator, Roles.Administrator))
            .AddPolicy(Policies.Admin, policy => policy.RequireRole(Roles.Administrator));

        services.AddAntiforgery(options => options.HeaderName = "X-CSRF-TOKEN");
        return services;
    }

    public static ClaimsPrincipal CreatePrincipal(UserAccount account, string scheme)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, account.Id.ToString()),
            new(ClaimTypes.Name, account.Username),
            new(ClaimTypes.Role, account.Role),
            new(SirarClaims.DisplayName, account.DisplayName)
        };

        if (account.Carnet is not null)
        {
            claims.Add(new Claim(SirarClaims.Carnet, account.Carnet));
        }

        if (account.MustChangePassword)
        {
            claims.Add(new Claim(SirarClaims.MustChangePassword, "true"));
        }

        return new ClaimsPrincipal(new ClaimsIdentity(claims, scheme, ClaimTypes.Name, ClaimTypes.Role));
    }

    private static Task ApiAwareRedirect(HttpContext context, string redirectUri, int statusCode)
    {
        if (context.Request.Path.StartsWithSegments("/api"))
        {
            context.Response.StatusCode = statusCode;
            return Task.CompletedTask;
        }

        context.Response.Redirect(redirectUri);
        return Task.CompletedTask;
    }
}

public sealed class TokenService(JwtOptions options)
{
    public (string Token, DateTime ExpiresAt) Create(UserAccount account)
    {
        var expiresAt = DateTime.UtcNow.AddHours(options.ExpirationHours);
        var principal = SecuritySetup.CreatePrincipal(account, JwtBearerDefaults.AuthenticationScheme);
        var credentials = new SigningCredentials(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(options.Key)), SecurityAlgorithms.HmacSha256);
        var token = new JwtSecurityToken(options.Issuer, options.Audience, principal.Claims, DateTime.UtcNow, expiresAt, credentials);
        return (new JwtSecurityTokenHandler().WriteToken(token), expiresAt);
    }
}

public static class ClaimsPrincipalExtensions
{
    public static string? GetCarnet(this ClaimsPrincipal user) => user.FindFirstValue(SirarClaims.Carnet);

    public static int? GetUserId(this ClaimsPrincipal user) =>
        int.TryParse(user.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;

    public static string GetDisplayName(this ClaimsPrincipal user) =>
        user.FindFirstValue(SirarClaims.DisplayName) ?? user.Identity?.Name ?? string.Empty;

    public static bool MustChangePassword(this ClaimsPrincipal user) => user.HasClaim(SirarClaims.MustChangePassword, "true");

    public static bool IsStaff(this ClaimsPrincipal user) =>
        user.IsInRole(Roles.Coordinator) || user.IsInRole(Roles.Administrator);

    // own record only
    public static bool CanAccessStudent(this ClaimsPrincipal user, string carnet) =>
        user.IsStaff() || (user.IsInRole(Roles.Student) && string.Equals(user.GetCarnet(), carnet, StringComparison.OrdinalIgnoreCase));
}
