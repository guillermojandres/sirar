using System.Collections;

namespace SIRAR.Core.Structures;

public sealed class SimpleList<T> : IEnumerable<T>
{
    private T[] items;

    public SimpleList(int capacity = 8)
    {
        items = new T[capacity < 1 ? 1 : capacity];
    }

    public int Count { get; private set; }

    public T this[int index]
    {
        get
        {
            EnsureIndex(index);
            return items[index];
        }
        set
        {
            EnsureIndex(index);
            items[index] = value;
        }
    }

    public void Add(T item)
    {
        if (Count == items.Length)
        {
            Array.Resize(ref items, items.Length * 2);
        }

        items[Count++] = item;
    }

    public void AddRange(IEnumerable<T> source)
    {
        foreach (var item in source)
        {
            Add(item);
        }
    }

    public bool Contains(T item)
    {
        var comparer = EqualityComparer<T>.Default;
        for (var i = 0; i < Count; i++)
        {
            if (comparer.Equals(items[i], item))
            {
                return true;
            }
        }

        return false;
    }

    public T[] ToArray()
    {
        var copy = new T[Count];
        Array.Copy(items, copy, Count);
        return copy;
    }

    public IEnumerator<T> GetEnumerator()
    {
        for (var i = 0; i < Count; i++)
        {
            yield return items[i];
        }
    }

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    private void EnsureIndex(int index)
    {
        if (index < 0 || index >= Count)
        {
            throw new ArgumentOutOfRangeException(nameof(index));
        }
    }
}
