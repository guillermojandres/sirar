using SIRAR.Core.Abstractions;
using SIRAR.Core.Enums;
using SIRAR.Core.Exceptions;
using SIRAR.Core.Models;
using SIRAR.Core.Structures;

namespace SIRAR.Core.Services;

public enum SortAlgorithm
{
    Bubble,
    QuickSort,
    HeapSort
}

// B4: pending alerts queue
public sealed class AlertQueue
{
    private readonly Lock sync = new();
    private readonly LinkedQueue<int> queue = new();

    public bool IsLoaded { get; private set; }

    public void Load(int[] alertIds)
    {
        lock (sync)
        {
            queue.Clear();
            foreach (var id in alertIds) queue.Enqueue(id);
            IsLoaded = true;
        }
    }

    public int? Peek()
    {
        lock (sync) return queue.IsEmpty ? null : queue.Peek();
    }

    public int[] ToArray()
    {
        lock (sync) return queue.ToArray();
    }

    public int Count
    {
        get { lock (sync) return queue.Count; }
    }

    public bool Remove(int alertId)
    {
        lock (sync)
        {
            if (queue.IsEmpty) return false;
            if (queue.Peek() == alertId)
            {
                queue.Dequeue();
                return true;
            }

            // rotate once to drop the id
            var found = false;
            var size = queue.Count;
            for (var i = 0; i < size; i++)
            {
                var current = queue.Dequeue();
                if (current == alertId && !found)
                {
                    found = true;
                    continue;
                }

                queue.Enqueue(current);
            }

            return found;
        }
    }
}

public sealed class AlertService(IAlertRepository alertRepository, AlertQueue queue)
{
    public async Task<AlertView[]> GetQueueAsync(CancellationToken cancellationToken = default)
    {
        var pending = await EnsureQueueAsync(cancellationToken);
        var ids = queue.ToArray();
        var ordered = new AlertView[ids.Length];
        var count = 0;
        foreach (var id in ids)
        {
            var alert = Find(pending, id);
            if (alert is not null) ordered[count++] = alert;
        }

        Array.Resize(ref ordered, count);
        return ordered;
    }

    public async Task<AlertView?> PeekAsync(CancellationToken cancellationToken = default)
    {
        var pending = await EnsureQueueAsync(cancellationToken);
        var id = queue.Peek();
        return id is null ? null : Find(pending, id.Value);
    }

    public Task<AlertView[]> GetAsync(string? status, CancellationToken cancellationToken = default) =>
        alertRepository.GetAsync(NormalizeStatus(status), cancellationToken);

    public Task<AlertView[]> GetByStudentAsync(int studentId, CancellationToken cancellationToken = default) =>
        alertRepository.GetByStudentAsync(studentId, cancellationToken);

    public async Task<AlertView> AttendAsync(int id, int? userId, string? notes, CancellationToken cancellationToken = default)
    {
        var alert = await alertRepository.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException($"Alerta {id} no existe.");
        if (alert.Status == AlertStatus.Attended)
        {
            throw new ConflictException($"La alerta {id} ya fue atendida.");
        }

        await alertRepository.AttendAsync(id, userId, notes?.Trim(), cancellationToken);
        queue.Remove(id);
        return (await alertRepository.GetByIdAsync(id, cancellationToken))!;
    }

    public async Task<AlertView> AttendNextAsync(int? userId, string? notes, CancellationToken cancellationToken = default)
    {
        await EnsureQueueAsync(cancellationToken);
        var id = queue.Peek() ?? throw new NotFoundException("No hay alertas pendientes en la cola.");
        return await AttendAsync(id, userId, notes, cancellationToken);
    }

    public async Task ReloadQueueAsync(CancellationToken cancellationToken = default)
    {
        var pending = await alertRepository.GetAsync(AlertStatus.Pending, cancellationToken);
        queue.Load(OrderForQueue(pending));
    }

    // B7: risk ranking
    public static StudentRisk[] RankByRisk(AlertView[] alerts, SortAlgorithm algorithm = SortAlgorithm.QuickSort)
    {
        var ranking = new StudentRisk[alerts.Length];
        for (var i = 0; i < alerts.Length; i++)
        {
            var alert = alerts[i];
            var rules = alert.AlertType.Split(',', StringSplitOptions.RemoveEmptyEntries);
            var score = RiskLevel.Weight(alert.RiskLevel) * 100 + rules.Length * 10;
            ranking[i] = new StudentRisk(alert.StudentId, alert.Carnet, alert.StudentName, alert.Cohort, rules, alert.RiskLevel, score, alert.Detail ?? string.Empty);
        }

        Comparison<StudentRisk> byScore = (a, b) =>
        {
            var compare = b.Score.CompareTo(a.Score);
            return compare != 0 ? compare : string.CompareOrdinal(a.Carnet, b.Carnet);
        };

        switch (algorithm)
        {
            case SortAlgorithm.Bubble:
                Sorting.BubbleSort(ranking, byScore);
                break;
            case SortAlgorithm.HeapSort:
                Sorting.HeapSort(ranking, byScore);
                break;
            default:
                Sorting.QuickSort(ranking, byScore);
                break;
        }

        return ranking;
    }

    private async Task<AlertView[]> EnsureQueueAsync(CancellationToken cancellationToken)
    {
        var pending = await alertRepository.GetAsync(AlertStatus.Pending, cancellationToken);
        if (!queue.IsLoaded || queue.Count != pending.Length)
        {
            queue.Load(OrderForQueue(pending));
        }

        return pending;
    }

    // high risk first, then oldest
    private static int[] OrderForQueue(AlertView[] pending)
    {
        var ordered = new AlertView[pending.Length];
        Array.Copy(pending, ordered, pending.Length);
        Sorting.QuickSort(ordered, (a, b) =>
        {
            var byLevel = RiskLevel.Weight(b.RiskLevel).CompareTo(RiskLevel.Weight(a.RiskLevel));
            if (byLevel != 0) return byLevel;
            var byDate = Nullable.Compare(a.CreatedAt, b.CreatedAt);
            return byDate != 0 ? byDate : a.Id.CompareTo(b.Id);
        });

        var ids = new int[ordered.Length];
        for (var i = 0; i < ordered.Length; i++) ids[i] = ordered[i].Id;
        return ids;
    }

    private static AlertView? Find(AlertView[] alerts, int id)
    {
        foreach (var alert in alerts)
        {
            if (alert.Id == id) return alert;
        }

        return null;
    }

    private static string? NormalizeStatus(string? status) => status?.Trim().ToLowerInvariant() switch
    {
        null or "" or "todas" => null,
        "pendiente" => AlertStatus.Pending,
        "atendida" => AlertStatus.Attended,
        _ => throw new BusinessRuleException("Estado inválido. Use 'pendiente' o 'atendida'.")
    };
}
