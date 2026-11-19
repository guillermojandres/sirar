using System.Runtime.CompilerServices;

namespace SIRAR.Core.Structures;

public static class Sorting
{
    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    public static void BubbleSort<T>(T[] items, Comparison<T> comparison)
    {
        for (var i = 0; i < items.Length - 1; i++)
        {
            var swapped = false;
            for (var j = 0; j < items.Length - 1 - i; j++)
            {
                if (comparison(items[j], items[j + 1]) > 0)
                {
                    Swap(items, j, j + 1);
                    swapped = true;
                }
            }

            if (!swapped)
            {
                return;
            }
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    public static void QuickSort<T>(T[] items, Comparison<T> comparison)
    {
        QuickSort(items, 0, items.Length - 1, comparison);
    }

    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    public static void HeapSort<T>(T[] items, Comparison<T> comparison)
    {
        var length = items.Length;
        for (var i = length / 2 - 1; i >= 0; i--)
        {
            SiftDown(items, i, length, comparison);
        }

        for (var end = length - 1; end > 0; end--)
        {
            Swap(items, 0, end);
            SiftDown(items, 0, end, comparison);
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    private static void QuickSort<T>(T[] items, int low, int high, Comparison<T> comparison)
    {
        // recurse on smaller side to bound stack depth
        while (low < high)
        {
            var pivot = Partition(items, low, high, comparison);
            if (pivot - low < high - pivot)
            {
                QuickSort(items, low, pivot - 1, comparison);
                low = pivot + 1;
            }
            else
            {
                QuickSort(items, pivot + 1, high, comparison);
                high = pivot - 1;
            }
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    private static int Partition<T>(T[] items, int low, int high, Comparison<T> comparison)
    {
        var middle = low + (high - low) / 2;
        if (comparison(items[middle], items[low]) < 0) Swap(items, middle, low);
        if (comparison(items[high], items[low]) < 0) Swap(items, high, low);
        if (comparison(items[middle], items[high]) < 0) Swap(items, middle, high);

        var pivot = items[high];
        var store = low - 1;
        for (var j = low; j < high; j++)
        {
            if (comparison(items[j], pivot) <= 0)
            {
                store++;
                Swap(items, store, j);
            }
        }

        Swap(items, store + 1, high);
        return store + 1;
    }

    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    private static void SiftDown<T>(T[] items, int root, int length, Comparison<T> comparison)
    {
        while (true)
        {
            var largest = root;
            var left = 2 * root + 1;
            var right = left + 1;
            if (left < length && comparison(items[left], items[largest]) > 0) largest = left;
            if (right < length && comparison(items[right], items[largest]) > 0) largest = right;
            if (largest == root)
            {
                return;
            }

            Swap(items, root, largest);
            root = largest;
        }
    }

    private static void Swap<T>(T[] items, int a, int b)
    {
        (items[a], items[b]) = (items[b], items[a]);
    }
}

public static class Searching
{
    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    public static int LinearSearch<T>(T[] items, T target, Comparison<T> comparison)
    {
        for (var i = 0; i < items.Length; i++)
        {
            if (comparison(items[i], target) == 0)
            {
                return i;
            }
        }

        return -1;
    }

    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    public static int BinarySearch<T>(T[] sortedItems, T target, Comparison<T> comparison)
    {
        var low = 0;
        var high = sortedItems.Length - 1;
        while (low <= high)
        {
            var middle = low + (high - low) / 2;
            var compare = comparison(sortedItems[middle], target);
            if (compare == 0)
            {
                return middle;
            }

            if (compare < 0)
            {
                low = middle + 1;
            }
            else
            {
                high = middle - 1;
            }
        }

        return -1;
    }
}
