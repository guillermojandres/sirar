namespace SIRAR.Core.Structures;

// edge: prerequisite -> dependent module
public sealed class DirectedGraph
{
    private sealed class EdgeNode(int target, EdgeNode? next)
    {
        public int Target { get; } = target;
        public EdgeNode? Next { get; set; } = next;
    }

    private const int White = 0;
    private const int Gray = 1;
    private const int Black = 2;

    private string[] vertices = new string[16];
    private EdgeNode?[] outgoing = new EdgeNode?[16];
    private EdgeNode?[] incoming = new EdgeNode?[16];
    private readonly BinarySearchTree<string, int> index = new();

    public int VertexCount { get; private set; }

    public int EdgeCount { get; private set; }

    public bool ContainsVertex(string code) => index.Contains(code);

    public string GetVertex(int position) => vertices[position];

    public int IndexOf(string code) => index.TryGet(code, out var position) ? position : -1;

    public int AddVertex(string code)
    {
        var existing = IndexOf(code);
        if (existing >= 0)
        {
            return existing;
        }

        if (VertexCount == vertices.Length)
        {
            var size = vertices.Length * 2;
            Array.Resize(ref vertices, size);
            Array.Resize(ref outgoing, size);
            Array.Resize(ref incoming, size);
        }

        vertices[VertexCount] = code;
        index.Insert(code, VertexCount);
        return VertexCount++;
    }

    public bool HasEdge(string from, string to)
    {
        var source = IndexOf(from);
        var target = IndexOf(to);
        if (source < 0 || target < 0)
        {
            return false;
        }

        for (var edge = outgoing[source]; edge is not null; edge = edge.Next)
        {
            if (edge.Target == target)
            {
                return true;
            }
        }

        return false;
    }

    public void AddEdge(string from, string to)
    {
        if (HasEdge(from, to))
        {
            return;
        }

        var source = AddVertex(from);
        var target = AddVertex(to);
        outgoing[source] = new EdgeNode(target, outgoing[source]);
        incoming[target] = new EdgeNode(source, incoming[target]);
        EdgeCount++;
    }

    public bool RemoveEdge(string from, string to)
    {
        var source = IndexOf(from);
        var target = IndexOf(to);
        if (source < 0 || target < 0)
        {
            return false;
        }

        var removed = RemoveFromList(ref outgoing[source], target);
        RemoveFromList(ref incoming[target], source);
        if (removed)
        {
            EdgeCount--;
        }

        return removed;
    }

    public SimpleList<string> GetDirectPrerequisites(string code) => Neighbors(incoming, code);

    public SimpleList<string> GetDirectDependents(string code) => Neighbors(outgoing, code);

    // BFS over dependents
    public SimpleList<string> Bfs(string start)
    {
        var result = new SimpleList<string>();
        var origin = IndexOf(start);
        if (origin < 0)
        {
            return result;
        }

        var visited = new bool[VertexCount];
        var queue = new LinkedQueue<int>();
        visited[origin] = true;
        queue.Enqueue(origin);
        while (!queue.IsEmpty)
        {
            var current = queue.Dequeue();
            result.Add(vertices[current]);
            for (var edge = outgoing[current]; edge is not null; edge = edge.Next)
            {
                if (!visited[edge.Target])
                {
                    visited[edge.Target] = true;
                    queue.Enqueue(edge.Target);
                }
            }
        }

        return result;
    }

    // DFS over dependents
    public SimpleList<string> Dfs(string start)
    {
        var result = new SimpleList<string>();
        var origin = IndexOf(start);
        if (origin < 0)
        {
            return result;
        }

        var visited = new bool[VertexCount];
        var stack = new LinkedStack<int>();
        stack.Push(origin);
        while (!stack.IsEmpty)
        {
            var current = stack.Pop();
            if (visited[current])
            {
                continue;
            }

            visited[current] = true;
            result.Add(vertices[current]);
            for (var edge = outgoing[current]; edge is not null; edge = edge.Next)
            {
                if (!visited[edge.Target])
                {
                    stack.Push(edge.Target);
                }
            }
        }

        return result;
    }

    // modules blocked directly or indirectly
    public int CountReachable(string code) => Math.Max(0, Bfs(code).Count - 1);

    public bool HasCycle()
    {
        var colors = new int[VertexCount];
        for (var i = 0; i < VertexCount; i++)
        {
            if (colors[i] == White && VisitForCycle(i, colors))
            {
                return true;
            }
        }

        return false;
    }

    // adding prerequisite -> module closes a cycle if module already reaches prerequisite
    public SimpleList<string>? FindCycleIfAdded(string prerequisite, string module)
    {
        if (prerequisite == module)
        {
            var self = new SimpleList<string>();
            self.Add(module);
            self.Add(module);
            return self;
        }

        var path = FindPath(module, prerequisite);
        if (path is null)
        {
            return null;
        }

        path.Add(module);
        return path;
    }

    public SimpleList<string>? FindPath(string from, string to)
    {
        var source = IndexOf(from);
        var target = IndexOf(to);
        if (source < 0 || target < 0)
        {
            return null;
        }

        var parents = new int[VertexCount];
        for (var i = 0; i < parents.Length; i++)
        {
            parents[i] = -1;
        }

        var visited = new bool[VertexCount];
        var queue = new LinkedQueue<int>();
        visited[source] = true;
        queue.Enqueue(source);
        while (!queue.IsEmpty)
        {
            var current = queue.Dequeue();
            if (current == target)
            {
                return BuildPath(parents, target);
            }

            for (var edge = outgoing[current]; edge is not null; edge = edge.Next)
            {
                if (!visited[edge.Target])
                {
                    visited[edge.Target] = true;
                    parents[edge.Target] = current;
                    queue.Enqueue(edge.Target);
                }
            }
        }

        return null;
    }

    private bool VisitForCycle(int vertex, int[] colors)
    {
        colors[vertex] = Gray;
        for (var edge = outgoing[vertex]; edge is not null; edge = edge.Next)
        {
            if (colors[edge.Target] == Gray)
            {
                return true;
            }

            if (colors[edge.Target] == White && VisitForCycle(edge.Target, colors))
            {
                return true;
            }
        }

        colors[vertex] = Black;
        return false;
    }

    private SimpleList<string> BuildPath(int[] parents, int target)
    {
        var stack = new LinkedStack<string>();
        for (var current = target; current >= 0; current = parents[current])
        {
            stack.Push(vertices[current]);
        }

        var path = new SimpleList<string>();
        while (!stack.IsEmpty)
        {
            path.Add(stack.Pop());
        }

        return path;
    }

    private SimpleList<string> Neighbors(EdgeNode?[] lists, string code)
    {
        var result = new SimpleList<string>();
        var position = IndexOf(code);
        if (position < 0)
        {
            return result;
        }

        for (var edge = lists[position]; edge is not null; edge = edge.Next)
        {
            result.Add(vertices[edge.Target]);
        }

        return result;
    }

    private static bool RemoveFromList(ref EdgeNode? head, int target)
    {
        if (head is null)
        {
            return false;
        }

        if (head.Target == target)
        {
            head = head.Next;
            return true;
        }

        for (var current = head; current.Next is not null; current = current.Next)
        {
            if (current.Next.Target == target)
            {
                current.Next = current.Next.Next;
                return true;
            }
        }

        return false;
    }
}
