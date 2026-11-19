using System.Collections;

namespace SIRAR.Core.Structures;

public sealed class SortedLinkedList<T> : IEnumerable<T>
{
    private sealed class Node(T value)
    {
        public T Value { get; } = value;
        public Node? Next { get; set; }
    }

    private readonly Comparison<T> comparison;
    private Node? head;

    public SortedLinkedList(Comparison<T> comparison)
    {
        this.comparison = comparison;
    }

    public int Count { get; private set; }

    public void Insert(T value)
    {
        var node = new Node(value);
        if (head is null || comparison(value, head.Value) < 0)
        {
            node.Next = head;
            head = node;
            Count++;
            return;
        }

        var current = head;
        while (current.Next is not null && comparison(current.Next.Value, value) <= 0)
        {
            current = current.Next;
        }

        node.Next = current.Next;
        current.Next = node;
        Count++;
    }

    public bool Remove(Predicate<T> match)
    {
        if (head is null)
        {
            return false;
        }

        if (match(head.Value))
        {
            head = head.Next;
            Count--;
            return true;
        }

        for (var current = head; current.Next is not null; current = current.Next)
        {
            if (match(current.Next.Value))
            {
                current.Next = current.Next.Next;
                Count--;
                return true;
            }
        }

        return false;
    }

    public void Traverse(Action<T> visit)
    {
        for (var current = head; current is not null; current = current.Next)
        {
            visit(current.Value);
        }
    }

    public T[] ToArray()
    {
        var result = new T[Count];
        var index = 0;
        Traverse(value => result[index++] = value);
        return result;
    }

    public IEnumerator<T> GetEnumerator()
    {
        for (var current = head; current is not null; current = current.Next)
        {
            yield return current.Value;
        }
    }

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
