using System.Collections;

namespace SIRAR.Core.Structures;

public sealed class LinkedQueue<T> : IEnumerable<T>
{
    private sealed class Node(T value)
    {
        public T Value { get; } = value;
        public Node? Next { get; set; }
    }

    private Node? head;
    private Node? tail;

    public int Count { get; private set; }

    public bool IsEmpty => Count == 0;

    public void Enqueue(T value)
    {
        var node = new Node(value);
        if (tail is null)
        {
            head = tail = node;
        }
        else
        {
            tail.Next = node;
            tail = node;
        }

        Count++;
    }

    public T Dequeue()
    {
        if (head is null)
        {
            throw new InvalidOperationException("Queue is empty.");
        }

        var value = head.Value;
        head = head.Next;
        if (head is null)
        {
            tail = null;
        }

        Count--;
        return value;
    }

    public T Peek()
    {
        if (head is null)
        {
            throw new InvalidOperationException("Queue is empty.");
        }

        return head.Value;
    }

    public void Clear()
    {
        head = tail = null;
        Count = 0;
    }

    public T[] ToArray()
    {
        var result = new T[Count];
        var index = 0;
        for (var current = head; current is not null; current = current.Next)
        {
            result[index++] = current.Value;
        }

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
