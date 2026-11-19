namespace SIRAR.Core.Structures;

public sealed class BinarySearchTree<TKey, TValue> where TKey : IComparable<TKey>
{
    private sealed class Node(TKey key, TValue value)
    {
        public TKey Key { get; } = key;
        public TValue Value { get; set; } = value;
        public Node? Left { get; set; }
        public Node? Right { get; set; }
    }

    private Node? root;

    public int Count { get; private set; }

    public void Insert(TKey key, TValue value)
    {
        root = Insert(root, key, value);
    }

    public bool TryGet(TKey key, out TValue value)
    {
        var current = root;
        while (current is not null)
        {
            var compare = key.CompareTo(current.Key);
            if (compare == 0)
            {
                value = current.Value;
                return true;
            }

            current = compare < 0 ? current.Left : current.Right;
        }

        value = default!;
        return false;
    }

    public bool Contains(TKey key) => TryGet(key, out _);

    public int Height() => Height(root);

    public SimpleList<TValue> InOrder()
    {
        var result = new SimpleList<TValue>(Count + 1);
        InOrder(root, result);
        return result;
    }

    public SimpleList<TValue> PreOrder()
    {
        var result = new SimpleList<TValue>(Count + 1);
        PreOrder(root, result);
        return result;
    }

    public SimpleList<TValue> PostOrder()
    {
        var result = new SimpleList<TValue>(Count + 1);
        PostOrder(root, result);
        return result;
    }

    private Node Insert(Node? node, TKey key, TValue value)
    {
        if (node is null)
        {
            Count++;
            return new Node(key, value);
        }

        var compare = key.CompareTo(node.Key);
        if (compare < 0)
        {
            node.Left = Insert(node.Left, key, value);
        }
        else if (compare > 0)
        {
            node.Right = Insert(node.Right, key, value);
        }
        else
        {
            node.Value = value;
        }

        return node;
    }

    private static int Height(Node? node)
    {
        if (node is null)
        {
            return 0;
        }

        return 1 + Math.Max(Height(node.Left), Height(node.Right));
    }

    private static void InOrder(Node? node, SimpleList<TValue> result)
    {
        if (node is null)
        {
            return;
        }

        InOrder(node.Left, result);
        result.Add(node.Value);
        InOrder(node.Right, result);
    }

    private static void PreOrder(Node? node, SimpleList<TValue> result)
    {
        if (node is null)
        {
            return;
        }

        result.Add(node.Value);
        PreOrder(node.Left, result);
        PreOrder(node.Right, result);
    }

    private static void PostOrder(Node? node, SimpleList<TValue> result)
    {
        if (node is null)
        {
            return;
        }

        PostOrder(node.Left, result);
        PostOrder(node.Right, result);
        result.Add(node.Value);
    }
}
