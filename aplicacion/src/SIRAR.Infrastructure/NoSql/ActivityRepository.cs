using MongoDB.Bson;
using MongoDB.Driver;
using SIRAR.Core.Abstractions;
using SIRAR.Core.Models;

namespace SIRAR.Infrastructure.NoSql;

public sealed class MongoOptions
{
    public string ConnectionString { get; set; } = string.Empty;
    public string Database { get; set; } = "sirar_nosql_db";
    public string Collection { get; set; } = "actividad_aula_virtual";
    public string StudentIdPrefix { get; set; } = "EST-";
}

public sealed class MongoContext
{
    private readonly Lazy<IMongoCollection<BsonDocument>?> collection;

    public MongoContext(MongoOptions options)
    {
        Options = options;
        collection = new Lazy<IMongoCollection<BsonDocument>?>(() =>
        {
            if (string.IsNullOrWhiteSpace(options.ConnectionString))
            {
                return null;
            }

            var settings = MongoClientSettings.FromConnectionString(options.ConnectionString);
            settings.ServerSelectionTimeout = TimeSpan.FromSeconds(5);
            return new MongoClient(settings).GetDatabase(options.Database).GetCollection<BsonDocument>(options.Collection);
        });
    }

    public MongoOptions Options { get; }

    public IMongoCollection<BsonDocument> Events =>
        collection.Value ?? throw new InvalidOperationException("MongoDB is not configured.");

    public bool IsConfigured => !string.IsNullOrWhiteSpace(Options.ConnectionString);
}

public sealed class ActivityRepository(MongoContext context) : IActivityRepository
{
    public Task<WeeklyActivity[]> GetWeeklyActivityAsync(int weeks, CancellationToken cancellationToken = default) =>
        AggregateWeeklyAsync(weeks, null, cancellationToken);

    public Task<WeeklyActivity[]> GetWeeklyActivityByStudentAsync(int studentId, int weeks, CancellationToken cancellationToken = default) =>
        AggregateWeeklyAsync(weeks, context.Options.StudentIdPrefix + studentId, cancellationToken);

    // aggregation 2: activity by module
    public async Task<ModuleActivity[]> GetModuleActivityAsync(CancellationToken cancellationToken = default)
    {
        var pipeline = new[]
        {
            new BsonDocument("$group", new BsonDocument
            {
                { "_id", "$moduloId" },
                { "events", new BsonDocument("$sum", 1) },
                { "minutes", new BsonDocument("$sum", "$duracionMin") },
                { "average", new BsonDocument("$avg", "$duracionMin") }
            }),
            new BsonDocument("$sort", new BsonDocument("events", -1))
        };

        var documents = await context.Events.Aggregate<BsonDocument>(pipeline, cancellationToken: cancellationToken).ToListAsync(cancellationToken);
        return documents
            .Select(d => new ModuleActivity(d["_id"].ToString()!, d["events"].ToInt32(), d["minutes"].ToInt32(), Math.Round(d["average"].ToDouble(), 2)))
            .ToArray();
    }

    // aggregation 1: weekly activity per student
    private async Task<WeeklyActivity[]> AggregateWeeklyAsync(int weeks, string? studentKey, CancellationToken cancellationToken)
    {
        var reference = await GetReferenceDateAsync(cancellationToken);
        if (reference is null)
        {
            return [];
        }

        var from = reference.Value.AddDays(-7 * weeks);
        var match = new BsonDocument("fecha", new BsonDocument { { "$gt", from }, { "$lte", reference.Value } });
        if (studentKey is not null)
        {
            match.Add("estudianteId", studentKey);
        }

        var pipeline = new[]
        {
            new BsonDocument("$match", match),
            new BsonDocument("$group", new BsonDocument
            {
                { "_id", new BsonDocument
                    {
                        { "student", "$estudianteId" },
                        { "week", new BsonDocument("$dateTrunc", new BsonDocument { { "date", "$fecha" }, { "unit", "week" } }) }
                    }
                },
                { "minutes", new BsonDocument("$sum", "$duracionMin") },
                { "events", new BsonDocument("$sum", 1) }
            }),
            new BsonDocument("$sort", new BsonDocument { { "_id.student", 1 }, { "_id.week", 1 } })
        };

        var documents = await context.Events.Aggregate<BsonDocument>(pipeline, cancellationToken: cancellationToken).ToListAsync(cancellationToken);
        var result = new List<WeeklyActivity>(documents.Count);
        foreach (var document in documents)
        {
            var id = document["_id"].AsBsonDocument;
            if (TryParseStudentId(id["student"].ToString(), out var studentId))
            {
                result.Add(new WeeklyActivity(studentId, id["week"].ToUniversalTime(), document["minutes"].ToInt32(), document["events"].ToInt32()));
            }
        }

        return [.. result];
    }

    // latest event keeps synthetic data current
    private async Task<DateTime?> GetReferenceDateAsync(CancellationToken cancellationToken)
    {
        var latest = await context.Events.Find(FilterDefinition<BsonDocument>.Empty)
            .Sort(new BsonDocument("fecha", -1))
            .Limit(1)
            .FirstOrDefaultAsync(cancellationToken);
        return latest?["fecha"].ToUniversalTime();
    }

    private bool TryParseStudentId(string? value, out int studentId)
    {
        studentId = 0;
        if (string.IsNullOrEmpty(value))
        {
            return false;
        }

        var prefix = context.Options.StudentIdPrefix;
        var raw = value.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) ? value[prefix.Length..] : value;
        return int.TryParse(raw, out studentId);
    }
}
