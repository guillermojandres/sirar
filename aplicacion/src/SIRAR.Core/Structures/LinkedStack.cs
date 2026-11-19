using System.Collections;

namespace SIRAR.Core.Structures;

public sealed class LinkedStack<T> : IEnumerable<T>
{
    private sealed class Node(T value, Node? next)
    {
        public T Value { get; } = value;
        public Node? Next { get; } = next;
    }

    private Node? top;

    public int Count { get; private set; }

    public bool IsEmpty => Count == 0;

    public void Push(T value)
    {
        top = new Node(value, top);
        Count++;
    }

    public T Pop()
    {
        if (top is null)
        {
            throw new InvalidOperationException("Stack is empty.");
        }

        var value = top.Value;
        top = top.Next;
        Count--;
        return value;
    }

    public T Peek()
    {
        if (top is null)
        {
            throw new InvalidOperationException("Stack is empty.");
        }

        return top.Value;
    }

    public void Clear()
    {
        top = null;
        Count = 0;
    }

    // bottom to top order
    public T[] ToArray()
    {
        var result = new T[Count];
        var index = Count - 1;
        for (var current = top; current is not null; current = current.Next)
        {
            result[index--] = current.Value;
        }

        return result;
    }

    public IEnumerator<T> GetEnumerator()
    {
        for (var current = top; current is not null; current = current.Next)
        {
            yield return current.Value;
        }
    }

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
