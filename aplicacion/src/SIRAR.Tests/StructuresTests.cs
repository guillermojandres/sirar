using SIRAR.Core.Structures;

namespace SIRAR.Tests;

public class StructuresTests
{
    private static DirectedGraph SampleGraph()
    {
        var graph = new DirectedGraph();
        graph.AddEdge("A", "B");
        graph.AddEdge("B", "C");
        graph.AddEdge("B", "D");
        graph.AddEdge("D", "E");
        return graph;
    }

    [Fact]
    public void Graph_traversals_and_reachability()
    {
        var graph = SampleGraph();
        Assert.Equal(["A", "B", "D", "C", "E"], graph.Bfs("A").ToArray());
        Assert.Equal(5, graph.Dfs("A").Count);
        Assert.Equal(4, graph.CountReachable("A"));
        Assert.False(graph.HasCycle());
    }

    [Fact]
    public void Graph_detects_cycle_before_adding_edge()
    {
        var graph = SampleGraph();
        var cycle = graph.FindCycleIfAdded("E", "A");
        Assert.NotNull(cycle);
        Assert.Equal(["A", "B", "D", "E", "A"], cycle!.ToArray());
        Assert.Null(graph.FindCycleIfAdded("A", "E"));
    }

    [Fact]
    public void Recursion_returns_chain_and_critical_path()
    {
        var graph = SampleGraph();
        Assert.Equal(["D", "B", "A"], RecursiveRoutes.GetPrerequisiteChain(graph, "E").ToArray());
        var path = RecursiveRoutes.GetLongestPendingPath(graph, _ => true);
        Assert.Equal(4, path.Length);
        Assert.Equal(["A", "B", "D", "E"], path.Modules);
    }

    [Fact]
    public void Recursion_survives_inconsistent_cyclic_data()
    {
        var graph = SampleGraph();
        graph.AddEdge("E", "A");
        var path = RecursiveRoutes.GetLongestPendingPath(graph, _ => true);
        Assert.True(path.Length <= 5);
        Assert.Equal(["D", "B", "A"], RecursiveRoutes.GetPrerequisiteChain(graph, "E").ToArray());
    }

    [Fact]
    public void Bst_insert_search_traversals_height()
    {
        var tree = new BinarySearchTree<string, int>();
        foreach (var key in new[] { "M", "C", "T", "A", "E" }) tree.Insert(key, key[0]);
        Assert.True(tree.TryGet("E", out var value));
        Assert.Equal('E', value);
        Assert.False(tree.Contains("Z"));
        Assert.Equal(3, tree.Height());
        Assert.Equal(new int[] { 'A', 'C', 'E', 'M', 'T' }, tree.InOrder().ToArray());
        Assert.Equal(new int[] { 'M', 'C', 'A', 'E', 'T' }, tree.PreOrder().ToArray());
        Assert.Equal(new int[] { 'A', 'E', 'C', 'T', 'M' }, tree.PostOrder().ToArray());
    }

    [Fact]
    public void Queue_is_fifo_and_stack_is_lifo()
    {
        var queue = new LinkedQueue<int>();
        var stack = new LinkedStack<int>();
        for (var i = 1; i <= 3; i++)
        {
            queue.Enqueue(i);
            stack.Push(i);
        }

        Assert.Equal(1, queue.Dequeue());
        Assert.Equal(3, stack.Pop());
        Assert.Equal([2, 3], queue.ToArray());
        Assert.Equal([1, 2], stack.ToArray());
    }

    [Fact]
    public void Sorted_linked_list_keeps_order()
    {
        var list = new SortedLinkedList<int>((a, b) => a.CompareTo(b));
        foreach (var value in new[] { 5, 1, 3, 4 }) list.Insert(value);
        Assert.True(list.Remove(v => v == 3));
        Assert.Equal([1, 4, 5], list.ToArray());
    }

    [Theory]
    [InlineData("bubble")]
    [InlineData("quick")]
    [InlineData("heap")]
    public void Sorting_algorithms_sort(string algorithm)
    {
        var random = new Random(1);
        var data = new int[500];
        for (var i = 0; i < data.Length; i++) data[i] = random.Next(1000);
        var expected = (int[])data.Clone();
        Array.Sort(expected);
        Comparison<int> compare = (a, b) => a.CompareTo(b);
        if (algorithm == "bubble") Sorting.BubbleSort(data, compare);
        else if (algorithm == "quick") Sorting.QuickSort(data, compare);
        else Sorting.HeapSort(data, compare);
        Assert.Equal(expected, data);
        Assert.Equal(expected[42], expected[Searching.BinarySearch(expected, expected[42], compare)]);
        Assert.Equal(-1, Searching.LinearSearch(expected, 5000, compare));
    }
}
