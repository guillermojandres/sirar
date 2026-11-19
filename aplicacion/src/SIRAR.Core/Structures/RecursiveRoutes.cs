namespace SIRAR.Core.Structures;

public sealed record CriticalPath(int Length, string[] Modules);

public static class RecursiveRoutes
{
    public const int MaxDepth = 256;

    // full prerequisite chain of a module
    public static SimpleList<string> GetPrerequisiteChain(DirectedGraph graph, string moduleCode)
    {
        var result = new SimpleList<string>();
        var visited = new bool[graph.VertexCount];
        var origin = graph.IndexOf(moduleCode);
        if (origin < 0)
        {
            return result;
        }

        visited[origin] = true;
        CollectPrerequisites(graph, moduleCode, visited, result, 0);
        return result;
    }

    // longest chain of pending modules
    public static CriticalPath GetLongestPendingPath(DirectedGraph graph, Func<string, bool> isPending)
    {
        var size = graph.VertexCount;
        var memo = new int[size];
        var next = new int[size];
        var onPath = new bool[size];
        for (var i = 0; i < size; i++)
        {
            memo[i] = -1;
            next[i] = -1;
        }

        var bestLength = 0;
        var bestStart = -1;
        for (var i = 0; i < size; i++)
        {
            if (!isPending(graph.GetVertex(i)))
            {
                continue;
            }

            var length = LongestFrom(graph, i, isPending, memo, next, onPath, 0);
            if (length > bestLength)
            {
                bestLength = length;
                bestStart = i;
            }
        }

        var modules = new string[bestLength];
        var position = 0;
        for (var current = bestStart; current >= 0 && position < bestLength; current = next[current])
        {
            modules[position++] = graph.GetVertex(current);
        }

        return new CriticalPath(bestLength, modules);
    }

    private static void CollectPrerequisites(DirectedGraph graph, string code, bool[] visited, SimpleList<string> result, int depth)
    {
        // base case: depth guard
        if (depth >= MaxDepth)
        {
            return;
        }

        var prerequisites = graph.GetDirectPrerequisites(code);
        // base case: no prerequisites
        if (prerequisites.Count == 0)
        {
            return;
        }

        foreach (var prerequisite in prerequisites)
        {
            var position = graph.IndexOf(prerequisite);
            if (visited[position])
            {
                continue;
            }

            visited[position] = true;
            result.Add(prerequisite);
            // recursive case
            CollectPrerequisites(graph, prerequisite, visited, result, depth + 1);
        }
    }

    private static int LongestFrom(DirectedGraph graph, int vertex, Func<string, bool> isPending, int[] memo, int[] next, bool[] onPath, int depth)
    {
        if (memo[vertex] >= 0)
        {
            return memo[vertex];
        }

        // base case: inconsistent data guard
        if (onPath[vertex] || depth >= MaxDepth)
        {
            return 0;
        }

        onPath[vertex] = true;
        var best = 0;
        foreach (var dependent in graph.GetDirectDependents(graph.GetVertex(vertex)))
        {
            if (!isPending(dependent))
            {
                continue;
            }

            var target = graph.IndexOf(dependent);
            // recursive case
            var length = LongestFrom(graph, target, isPending, memo, next, onPath, depth + 1);
            if (length > best)
            {
                best = length;
                next[vertex] = target;
            }
        }

        onPath[vertex] = false;
        memo[vertex] = best + 1;
        return memo[vertex];
    }
}
