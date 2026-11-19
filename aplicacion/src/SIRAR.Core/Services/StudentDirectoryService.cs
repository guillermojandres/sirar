using SIRAR.Core.Abstractions;
using SIRAR.Core.Models;
using SIRAR.Core.Structures;

namespace SIRAR.Core.Services;

// B3: student index by carnet
public sealed class StudentIndex
{
    private readonly Lock sync = new();
    private BinarySearchTree<string, StudentSummary>? tree;

    public BinarySearchTree<string, StudentSummary>? Get()
    {
        lock (sync) return tree;
    }

    public void Set(BinarySearchTree<string, StudentSummary> value)
    {
        lock (sync) tree = value;
    }
}

public sealed record StudentIndexStats(int Count, int Height);

public enum SearchMethod
{
    Bst,
    Binary,
    Sequential
}

public sealed class StudentDirectoryService(IStudentRepository studentRepository, StudentIndex index)
{
    public async Task<StudentSummary?> FindByCarnetAsync(string carnet, CancellationToken cancellationToken = default)
    {
        var tree = await GetTreeAsync(cancellationToken);
        return tree.TryGet(carnet.Trim(), out var student) ? student : null;
    }

    // B3 tree or B7 binary / sequential search over sorted carnets
    public async Task<StudentSummary?> FindByCarnetAsync(string carnet, SearchMethod method, CancellationToken cancellationToken = default)
    {
        if (method == SearchMethod.Bst)
        {
            return await FindByCarnetAsync(carnet, cancellationToken);
        }

        var sorted = (await GetTreeAsync(cancellationToken)).InOrder().ToArray();
        var target = new StudentSummary(0, carnet.Trim(), string.Empty, 0);
        Comparison<StudentSummary> byCarnet = (a, b) => string.CompareOrdinal(a.Carnet, b.Carnet);
        var index = method == SearchMethod.Binary
            ? Searching.BinarySearch(sorted, target, byCarnet)
            : Searching.LinearSearch(sorted, target, byCarnet);
        return index >= 0 ? sorted[index] : null;
    }

    public async Task<StudentSummary[]> GetAllAsync(CancellationToken cancellationToken = default) =>
        (await GetTreeAsync(cancellationToken)).InOrder().ToArray();

    public async Task<StudentIndexStats> GetStatsAsync(CancellationToken cancellationToken = default)
    {
        var tree = await GetTreeAsync(cancellationToken);
        return new StudentIndexStats(tree.Count, tree.Height());
    }

    private async Task<BinarySearchTree<string, StudentSummary>> GetTreeAsync(CancellationToken cancellationToken)
    {
        var cached = index.Get();
        if (cached is not null)
        {
            return cached;
        }

        var students = await studentRepository.GetSummariesAsync(cancellationToken);
        Sorting.QuickSort(students, (a, b) => string.CompareOrdinal(a.Carnet, b.Carnet));
        var tree = new BinarySearchTree<string, StudentSummary>();
        InsertBalanced(students, 0, students.Length - 1, tree);
        index.Set(tree);
        return tree;
    }

    private static void InsertBalanced(StudentSummary[] sorted, int low, int high, BinarySearchTree<string, StudentSummary> tree)
    {
        if (low > high)
        {
            return;
        }

        var middle = low + (high - low) / 2;
        tree.Insert(sorted[middle].Carnet, sorted[middle]);
        InsertBalanced(sorted, low, middle - 1, tree);
        InsertBalanced(sorted, middle + 1, high, tree);
    }
}
