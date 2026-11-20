using System.Diagnostics;
using SIRAR.Core.Abstractions;
using SIRAR.Core.Entities;
using SIRAR.Core.Enums;
using SIRAR.Core.Models;
using SIRAR.Core.Structures;

namespace SIRAR.Core.Services;

public sealed class AlertEngineService(
    IStudentRepository studentRepository,
    IAlertRepository alertRepository,
    IActivityRepository activityRepository,
    CurriculumGraphService graphService,
    ParameterService parameterService,
    AlertService alertService)
{
    public async Task<AlertGenerationResult> GenerateAsync(CancellationToken cancellationToken = default)
    {
        var watch = Stopwatch.StartNew();
        var settings = await parameterService.GetSettingsAsync(cancellationToken);
        var snapshot = await graphService.GetSnapshotAsync(cancellationToken);
        var latestCycle = await studentRepository.GetLatestCycleCodeAsync(cancellationToken);
        var students = await studentRepository.GetSummariesAsync(cancellationToken);
        var histories = GroupHistory(await studentRepository.GetAllHistoryAsync(cancellationToken));
        var activity = await LoadActivityAsync(settings.ActivityWeeks, cancellationToken);
        var pending = IndexPending(await alertRepository.GetPendingEntitiesAsync(cancellationToken));

        var created = new SimpleList<Alert>();
        var updated = new SimpleList<Alert>();
        var cleared = new SimpleList<Alert>();
        int medium = 0, high = 0;
        var now = DateTime.Now;

        foreach (var summary in students)
        {
            histories.TryGet(summary.Id, out var records);
            var student = new Student { Id = summary.Id, Carnet = summary.Carnet, Cohort = summary.Cohort };
            var map = AcademicPathService.Evaluate(student, records?.ToArray() ?? [], snapshot, settings, latestCycle);
            var risk = EvaluateRules(map, settings, activity, summary.Id);
            pending.TryGet(summary.Id, out var existing);

            if (risk.Rules.Count == 0)
            {
                if (existing is not null)
                {
                    existing.Status = AlertStatus.Attended;
                    existing.AttendedAt = now;
                    existing.Notes = "Resuelta automáticamente: el estudiante ya no cumple reglas de alerta.";
                    cleared.Add(existing);
                }

                continue;
            }

            var level = ResolveLevel(risk.Rules.Count, settings);
            if (level == RiskLevel.High) high++;
            else if (level == RiskLevel.Medium) medium++;

            var alert = existing ?? new Alert { StudentId = summary.Id, Status = AlertStatus.Pending, CreatedAt = now };
            alert.AlertType = string.Join(",", risk.Rules);
            alert.RiskLevel = level;
            alert.ActiveRules = risk.Rules.Count;
            // B2: critical path adds context to the alert
            var path = map.Progress.CriticalPath;
            if (path.Length > 0)
            {
                risk.Details.Add($"Ruta crítica pendiente: {path.Length} ciclos · {string.Join(" → ", path.Modules)}");
            }

            alert.Detail = string.Join(" | ", risk.Details);
            if (existing is null) created.Add(alert);
            else updated.Add(alert);
        }

        await alertRepository.SaveAsync(created.ToArray(), updated.ToArray(), cleared.ToArray(), cancellationToken);
        await alertService.ReloadQueueAsync(cancellationToken);
        watch.Stop();
        return new AlertGenerationResult(students.Length, created.Count + updated.Count, medium, high, cleared.Count, watch.ElapsedMilliseconds);
    }

    public static string ResolveLevel(int rules, AlertSettings settings)
    {
        if (rules >= settings.HighRiskRules) return RiskLevel.High;
        if (rules >= settings.MediumRiskRules) return RiskLevel.Medium;
        return RiskLevel.Low;
    }

    private sealed record RuleEvaluation(SimpleList<string> Rules, SimpleList<string> Details);

    private static RuleEvaluation EvaluateRules(
        CurriculumMap map,
        AlertSettings settings,
        BinarySearchTree<int, SimpleList<WeeklyActivity>>? activity,
        int studentId)
    {
        var rules = new SimpleList<string>();
        var details = new SimpleList<string>();

        // R4: failed module blocking many
        foreach (var module in map.Modules)
        {
            if (module.State == ModuleState.Pending && module.Dependents >= settings.BlockingThreshold)
            {
                rules.Add(AlertRules.Blocking);
                details.Add($"R4: {module.Code} reprobado bloquea {module.Dependents} módulos");
                break;
            }
        }

        // R5: progress below expected
        var progress = map.Progress;
        if (progress.ExpectedModules > 0 && progress.ExpectedProgress < settings.ProgressPercentage)
        {
            rules.Add(AlertRules.Progress);
            details.Add($"R5: avance {progress.ExpectedProgress}% de lo esperado al ciclo {progress.CurrentCycle} · mínimo {settings.ProgressPercentage}%");
        }

        // R6: low weekly activity
        if (activity is not null)
        {
            activity.TryGet(studentId, out var weeks);
            var activeWeeks = 0;
            var totalMinutes = 0;
            if (weeks is not null)
            {
                foreach (var week in weeks)
                {
                    totalMinutes += week.Minutes;
                    if (week.Minutes >= settings.ActivityThreshold) activeWeeks++;
                }
            }

            if (activeWeeks == 0)
            {
                rules.Add(AlertRules.Activity);
                details.Add($"R6: {totalMinutes} min en las últimas {settings.ActivityWeeks} semanas · umbral {settings.ActivityThreshold} min por semana");
            }
        }

        return new RuleEvaluation(rules, details);
    }

    private async Task<BinarySearchTree<int, SimpleList<WeeklyActivity>>?> LoadActivityAsync(int weeks, CancellationToken cancellationToken)
    {
        WeeklyActivity[] rows;
        try
        {
            rows = await activityRepository.GetWeeklyActivityAsync(weeks, cancellationToken);
        }
        catch (Exception)
        {
            // nosql unavailable: skip R6
            return null;
        }

        var tree = new BinarySearchTree<int, SimpleList<WeeklyActivity>>();
        foreach (var row in rows)
        {
            if (!tree.TryGet(row.StudentId, out var list))
            {
                list = new SimpleList<WeeklyActivity>();
                tree.Insert(row.StudentId, list);
            }

            list.Add(row);
        }

        return tree;
    }

    private static BinarySearchTree<int, SimpleList<HistoryRecord>> GroupHistory(HistoryRecord[] records)
    {
        var sorted = new HistoryRecord[records.Length];
        Array.Copy(records, sorted, records.Length);
        Sorting.QuickSort(sorted, (a, b) => a.StudentId.CompareTo(b.StudentId));

        var tree = new BinarySearchTree<int, SimpleList<HistoryRecord>>();
        InsertBalanced(sorted, 0, sorted.Length - 1, tree);
        foreach (var record in sorted)
        {
            tree.TryGet(record.StudentId, out var list);
            list.Add(record);
        }

        return tree;
    }

    // median insertion keeps the tree balanced
    private static void InsertBalanced(HistoryRecord[] sorted, int low, int high, BinarySearchTree<int, SimpleList<HistoryRecord>> tree)
    {
        if (low > high)
        {
            return;
        }

        var middle = low + (high - low) / 2;
        if (!tree.Contains(sorted[middle].StudentId))
        {
            tree.Insert(sorted[middle].StudentId, new SimpleList<HistoryRecord>());
        }

        InsertBalanced(sorted, low, middle - 1, tree);
        InsertBalanced(sorted, middle + 1, high, tree);
    }

    private static BinarySearchTree<int, Alert> IndexPending(Alert[] alerts)
    {
        var tree = new BinarySearchTree<int, Alert>();
        foreach (var alert in alerts)
        {
            if (!tree.Contains(alert.StudentId))
            {
                tree.Insert(alert.StudentId, alert);
            }
        }

        return tree;
    }
}
