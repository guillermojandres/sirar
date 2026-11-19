using SIRAR.Core.Abstractions;
using SIRAR.Core.Entities;

namespace SIRAR.Web.Infrastructure;

// access log for api calls and writes
public sealed class AuditMiddleware(RequestDelegate next, ILogger<AuditMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context, IAuditRepository auditRepository)
    {
        await next(context);

        var path = context.Request.Path.Value ?? string.Empty;
        var isApi = path.StartsWith("/api", StringComparison.OrdinalIgnoreCase);
        var isWrite = !HttpMethods.IsGet(context.Request.Method) && !HttpMethods.IsHead(context.Request.Method);
        if (!isApi && !isWrite)
        {
            return;
        }

        try
        {
            await auditRepository.AddAsync(new AccessAudit
            {
                Username = context.User.Identity?.IsAuthenticated == true ? context.User.Identity.Name : null,
                Action = context.Request.Method,
                Path = path.Length > 300 ? path[..300] : path,
                IpAddress = context.Connection.RemoteIpAddress?.ToString(),
                StatusCode = context.Response.StatusCode,
                CreatedAt = DateTime.Now
            });
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception, "Audit write failed");
        }
    }
}
