using System.Diagnostics;
using System.Runtime.CompilerServices;

namespace SIRAR.Core.Structures;

public sealed record BenchmarkRow(string Algorithm, string Complexity, int Size, double Milliseconds);

public static class BenchmarkRunner
{
    public static readonly int[] DefaultSizes = [1000, 5000, 20000];

    private const int SearchLookups = 1000;
    private const int Repetitions = 5;
    private const int WarmUpRounds = 40;

    public static SimpleList<BenchmarkRow> Run(int[] sizes, int seed = 2026)
    {
        Comparison<double> byRisk = CompareRiskDescending;
        Comparison<string> byCarnet = CompareCarnet;
        WarmUp(byRisk, byCarnet);
        // discarded pass so every measured run uses optimized code
        Measure([1000, 5000], seed, byRisk, byCarnet);
        return Measure(sizes, seed, byRisk, byCarnet);
    }

    private static SimpleList<BenchmarkRow> Measure(int[] sizes, int seed, Comparison<double> byRisk, Comparison<string> byCarnet)
    {
        var rows = new SimpleList<BenchmarkRow>();
        foreach (var size in sizes)
        {
            var random = new Random(seed + size);
            var scores = new double[size];
            for (var i = 0; i < size; i++)
            {
                scores[i] = random.NextDouble() * 100;
            }

            // bubble at large sizes is slow: fewer repetitions
            var bubbleRuns = size >= 20000 ? 1 : Repetitions;
            rows.Add(MeasureSort("Burbuja", "O(n²)", size, scores, bubbleRuns, data => Sorting.BubbleSort(data, byRisk)));
            rows.Add(MeasureSort("Quicksort", "O(n log n)", size, scores, Repetitions, data => Sorting.QuickSort(data, byRisk)));
            rows.Add(MeasureSort("Heapsort", "O(n log n)", size, scores, Repetitions, data => Sorting.HeapSort(data, byRisk)));

            var carnets = new string[size];
            for (var i = 0; i < size; i++)
            {
                carnets[i] = (100000 + i * 3).ToString();
            }

            var targets = new string[SearchLookups];
            for (var i = 0; i < SearchLookups; i++)
            {
                targets[i] = carnets[random.Next(size)];
            }

            rows.Add(MeasureRun($"Búsqueda secuencial (x{SearchLookups})", "O(n)", size, () =>
            {
                foreach (var target in targets) Searching.LinearSearch(carnets, target, byCarnet);
            }));
            rows.Add(MeasureRun($"Búsqueda binaria (x{SearchLookups})", "O(log n)", size, () =>
            {
                foreach (var target in targets) Searching.BinarySearch(carnets, target, byCarnet);
            }));
        }

        return rows;
    }

    // enough calls for the jit to reach optimized code
    private static void WarmUp(Comparison<double> byRisk, Comparison<string> byCarnet)
    {
        var random = new Random(1);
        var scores = new double[500];
        var carnets = new string[500];
        for (var i = 0; i < scores.Length; i++)
        {
            scores[i] = random.NextDouble();
            carnets[i] = (100000 + i).ToString();
        }

        for (var round = 0; round < WarmUpRounds; round++)
        {
            Sorting.BubbleSort((double[])scores.Clone(), byRisk);
            Sorting.QuickSort((double[])scores.Clone(), byRisk);
            Sorting.HeapSort((double[])scores.Clone(), byRisk);
            for (var i = 0; i < carnets.Length; i += 10)
            {
                Searching.LinearSearch(carnets, carnets[i], byCarnet);
                Searching.BinarySearch(carnets, carnets[i], byCarnet);
            }
        }
    }

    private static BenchmarkRow MeasureSort(string name, string complexity, int size, double[] source, int runs, Action<double[]> sort)
    {
        var times = new double[runs];
        for (var run = 0; run < runs; run++)
        {
            var data = new double[source.Length];
            Array.Copy(source, data, source.Length);
            var watch = Stopwatch.StartNew();
            sort(data);
            watch.Stop();
            times[run] = watch.Elapsed.TotalMilliseconds;
        }

        return new BenchmarkRow(name, complexity, size, Math.Round(Median(times), 3));
    }

    private static BenchmarkRow MeasureRun(string name, string complexity, int size, Action action)
    {
        var times = new double[Repetitions];
        for (var run = 0; run < Repetitions; run++)
        {
            var watch = Stopwatch.StartNew();
            action();
            watch.Stop();
            times[run] = watch.Elapsed.TotalMilliseconds;
        }

        return new BenchmarkRow(name, complexity, size, Math.Round(Median(times), 3));
    }

    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    private static int CompareRiskDescending(double a, double b) => b.CompareTo(a);

    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    private static int CompareCarnet(string a, string b) => string.CompareOrdinal(a, b);

    // median is robust to gc and scheduling noise
    private static double Median(double[] values)
    {
        var sorted = new double[values.Length];
        Array.Copy(values, sorted, values.Length);
        Sorting.HeapSort(sorted, (a, b) => a.CompareTo(b));
        var middle = sorted.Length / 2;
        return sorted.Length % 2 == 1 ? sorted[middle] : (sorted[middle - 1] + sorted[middle]) / 2;
    }
}
