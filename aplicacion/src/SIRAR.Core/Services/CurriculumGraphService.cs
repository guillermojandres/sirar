using SIRAR.Core.Abstractions;
using SIRAR.Core.Entities;
using SIRAR.Core.Exceptions;
using SIRAR.Core.Models;
using SIRAR.Core.Structures;

namespace SIRAR.Core.Services;

public sealed class CurriculumSnapshot
{
    public CurriculumSnapshot(Module[] modules, CurriculumEdge[] edges)
    {
        Modules = modules;
        Edges = edges;
        foreach (var module in modules)
        {
            Graph.AddVertex(module.Code);
            ByCode.Insert(module.Code, module);
        }

        foreach (var edge in edges)
        {
            Graph.AddEdge(edge.From, edge.To);
        }
    }

    public Module[] Modules { get; }
    public CurriculumEdge[] Edges { get; }
    public DirectedGraph Graph { get; } = new();
    public BinarySearchTree<string, Module> ByCode { get; } = new();
}

public sealed class CurriculumGraphCache
{
    private readonly Lock sync = new();
    private CurriculumSnapshot? snapshot;

    public CurriculumSnapshot? Get()
    {
        lock (sync) return snapshot;
    }

    public void Set(CurriculumSnapshot value)
    {
        lock (sync) snapshot = value;
    }

    public void Invalidate()
    {
        lock (sync) snapshot = null;
    }
}

public sealed class CurriculumGraphService(ICurriculumRepository curriculumRepository, CurriculumGraphCache cache)
{
    public async Task<CurriculumSnapshot> GetSnapshotAsync(CancellationToken cancellationToken = default)
    {
        var cached = cache.Get();
        if (cached is not null)
        {
            return cached;
        }

        var modules = await curriculumRepository.GetModulesAsync(cancellationToken);
        var edges = await curriculumRepository.GetEdgesAsync(cancellationToken);
        var snapshot = new CurriculumSnapshot(modules, edges);
        cache.Set(snapshot);
        return snapshot;
    }

    public void Invalidate() => cache.Invalidate();

    // B1 direct + B2 recursive chain + blocked modules
    public async Task<ModulePrerequisites> GetModulePrerequisitesAsync(string moduleCode, CancellationToken cancellationToken = default)
    {
        var snapshot = await GetSnapshotAsync(cancellationToken);
        var code = moduleCode.Trim().ToUpperInvariant();
        if (!snapshot.ByCode.TryGet(code, out var module))
        {
            throw new NotFoundException($"Módulo '{moduleCode}' no existe.");
        }

        var reachable = snapshot.Graph.Bfs(code);
        var blocked = new string[Math.Max(0, reachable.Count - 1)];
        for (var i = 1; i < reachable.Count; i++) blocked[i - 1] = reachable[i];

        return new ModulePrerequisites(
            module.Code,
            module.Name,
            snapshot.Graph.GetDirectPrerequisites(code).ToArray(),
            RecursiveRoutes.GetPrerequisiteChain(snapshot.Graph, code).ToArray(),
            blocked);
    }
}
