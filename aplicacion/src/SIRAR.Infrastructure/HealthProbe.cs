using Microsoft.EntityFrameworkCore;
using MongoDB.Bson;
using SIRAR.Core.Abstractions;
using SIRAR.Infrastructure.NoSql;
using SIRAR.Infrastructure.Persistence;

namespace SIRAR.Infrastructure;

public sealed class HealthProbe(SirarDbContext db, MongoContext mongo) : IHealthProbe
{
    public async Task<HealthStatus> CheckAsync(CancellationToken cancellationToken = default)
    {
        var postgres = await db.Database.CanConnectAsync(cancellationToken);
        var mongoOk = false;
        string? detail = null;
        if (mongo.IsConfigured)
        {
            try
            {
                await mongo.Events.Database.RunCommandAsync<BsonDocument>(new BsonDocument("ping", 1), cancellationToken: cancellationToken);
                mongoOk = true;
            }
            catch (Exception exception)
            {
                detail = exception.GetType().Name;
            }
        }
        else
        {
            detail = "MongoDB not configured";
        }

        return new HealthStatus(postgres, mongoOk, detail);
    }
}
