using SIRAR.Core.Abstractions;
using SIRAR.Core.Entities;
using SIRAR.Core.Enums;
using SIRAR.Core.Exceptions;
using SIRAR.Core.Models;
using SIRAR.Core.Structures;

namespace SIRAR.Core.Services;

public sealed class AcademicPathService(
    IStudentRepository studentRepository,
    CurriculumGraphService graphService,
    ParameterService parameterService)
{
    private sealed class Attempt(HistoryRecord latest)
    {
        public HistoryRecord Latest { get; set; } = latest;
        public bool IsApproved { get; set; }
        public bool HasFailed { get; set; }
    }

    public async Task<CurriculumMap> GetCurriculumMapAsync(string carnet, CancellationToken cancellationToken = default)
    {
        var student = await studentRepository.GetByCarnetAsync(carnet, cancellationToken)
            ?? throw new NotFoundException($"Estudiante con carnet '{carnet}' no existe.");
        var history = await studentRepository.GetHistoryAsync(student.Id, cancellationToken);
        var snapshot = await graphService.GetSnapshotAsync(cancellationToken);
        var settings = await parameterService.GetSettingsAsync(cancellationToken);
        var latestCycle = await studentRepository.GetLatestCycleCodeAsync(cancellationToken);
        return Evaluate(student, history, snapshot, settings, latestCycle);
    }

    public async Task<StudentProgress> GetProgressAsync(string carnet, CancellationToken cancellationToken = default) =>
        (await GetCurriculumMapAsync(carnet, cancellationToken)).Progress;

    public async Task<ModuleStatus[]> GetAvailableModulesAsync(string carnet, CancellationToken cancellationToken = default)
    {
        var map = await GetCurriculumMapAsync(carnet, cancellationToken);
        var available = new SimpleList<ModuleStatus>();
        foreach (var module in map.Modules)
        {
            if (IsEnrollable(module.State))
            {
                available.Add(module);
            }
        }

        return available.ToArray();
    }

    // B6: history ordered by cycle
    public async Task<SortedLinkedList<HistoryRecord>> GetHistoryAsync(string carnet, CancellationToken cancellationToken = default)
    {
        var student = await studentRepository.GetByCarnetAsync(carnet, cancellationToken)
            ?? throw new NotFoundException($"Estudiante con carnet '{carnet}' no existe.");
        var records = await studentRepository.GetHistoryAsync(student.Id, cancellationToken);
        var history = new SortedLinkedList<HistoryRecord>(CompareByCycle);
        foreach (var record in records)
        {
            history.Insert(record);
        }

        return history;
    }

    public static bool IsEnrollable(ModuleState state) => state is ModuleState.Available or ModuleState.Pending;

    public static bool IsApproved(HistoryRecord record, decimal minimumGrade) =>
        record.Status != GradeStatus.InProgress
        && record.Status != GradeStatus.Withdrawn
        && record.FinalGrade.HasValue
        && record.FinalGrade.Value >= minimumGrade;

    public static int GetCurrentCycle(int cohort, string? latestCycleCode, int maxCycle)
    {
        if (latestCycleCode is null || latestCycleCode.Length < 7
            || !int.TryParse(latestCycleCode[..4], out var year)
            || !int.TryParse(latestCycleCode[5..], out var number))
        {
            return 1;
        }

        var current = (year - cohort) * 2 + number;
        return Math.Clamp(current, 1, Math.Max(1, maxCycle));
    }

    public static CurriculumMap Evaluate(
        Student student,
        HistoryRecord[] history,
        CurriculumSnapshot snapshot,
        AlertSettings settings,
        string? latestCycleCode)
    {
        var attempts = BuildAttempts(history, settings.MinimumGrade);
        var graph = snapshot.Graph;
        var modules = new ModuleStatus[snapshot.Modules.Length];
        var maxCycle = 1;
        int approved = 0, inProgress = 0, failed = 0, approvedCredits = 0;

        for (var i = 0; i < snapshot.Modules.Length; i++)
        {
            var module = snapshot.Modules[i];
            maxCycle = Math.Max(maxCycle, module.SuggestedCycle);
            attempts.TryGet(module.Code, out var attempt);
            var prerequisites = graph.GetDirectPrerequisites(module.Code).ToArray();
            var missing = new SimpleList<string>();
            foreach (var prerequisite in prerequisites)
            {
                if (!attempts.TryGet(prerequisite, out var prerequisiteAttempt) || !prerequisiteAttempt.IsApproved)
                {
                    missing.Add(prerequisite);
                }
            }

            var state = ResolveState(attempt, missing.Count);
            switch (state)
            {
                case ModuleState.Approved:
                    approved++;
                    approvedCredits += module.Credits;
                    break;
                case ModuleState.InProgress:
                    inProgress++;
                    break;
            }

            if (attempt is { IsApproved: false, HasFailed: true })
            {
                failed++;
            }

            modules[i] = new ModuleStatus(
                module.Code,
                module.Name,
                module.Credits,
                module.SuggestedCycle,
                state,
                attempt?.Latest.FinalGrade,
                prerequisites,
                missing.ToArray(),
                graph.CountReachable(module.Code));
        }

        var currentCycle = GetCurrentCycle(student.Cohort, latestCycleCode, maxCycle);
        var expected = 0;
        var onTrack = 0;
        foreach (var module in modules)
        {
            if (module.SuggestedCycle > currentCycle)
            {
                continue;
            }

            expected++;
            if (module.State is ModuleState.Approved or ModuleState.InProgress)
            {
                onTrack++;
            }
        }

        var total = snapshot.Modules.Length;
        var criticalPath = RecursiveRoutes.GetLongestPendingPath(graph, code =>
            !attempts.TryGet(code, out var attempt) || !attempt.IsApproved);

        var progress = new StudentProgress(
            student.Id,
            student.Carnet,
            student.FullName,
            student.Cohort,
            currentCycle,
            total,
            approved,
            inProgress,
            failed,
            approvedCredits,
            Percentage(approved, total),
            expected,
            Percentage(onTrack, expected),
            Average(history),
            criticalPath);

        var edges = new CurriculumEdge[snapshot.Edges.Length];
        Array.Copy(snapshot.Edges, edges, edges.Length);
        return new CurriculumMap(progress, modules, edges);
    }

    private static BinarySearchTree<string, Attempt> BuildAttempts(HistoryRecord[] history, decimal minimumGrade)
    {
        var attempts = new BinarySearchTree<string, Attempt>();
        foreach (var record in history)
        {
            var isApproved = IsApproved(record, minimumGrade);
            var hasFailed = record.Status is GradeStatus.Failed or GradeStatus.Withdrawn
                || (record.Status == GradeStatus.Approved && !isApproved);
            if (!attempts.TryGet(record.ModuleCode, out var attempt))
            {
                attempt = new Attempt(record);
                attempts.Insert(record.ModuleCode, attempt);
            }
            else if (record.CycleStart >= attempt.Latest.CycleStart)
            {
                attempt.Latest = record;
            }

            attempt.IsApproved |= isApproved;
            attempt.HasFailed |= hasFailed;
        }

        return attempts;
    }

    private static ModuleState ResolveState(Attempt? attempt, int missingPrerequisites)
    {
        if (attempt is { IsApproved: true })
        {
            return ModuleState.Approved;
        }

        if (attempt?.Latest.Status == GradeStatus.InProgress)
        {
            return ModuleState.InProgress;
        }

        if (missingPrerequisites > 0)
        {
            return ModuleState.Blocked;
        }

        return attempt is { HasFailed: true } ? ModuleState.Pending : ModuleState.Available;
    }

    private static decimal? Average(HistoryRecord[] history)
    {
        decimal sum = 0;
        var count = 0;
        foreach (var record in history)
        {
            if (record.FinalGrade.HasValue && record.Status is not (GradeStatus.InProgress or GradeStatus.Withdrawn))
            {
                sum += record.FinalGrade.Value;
                count++;
            }
        }

        return count == 0 ? null : Math.Round(sum / count, 2);
    }

    private static decimal Percentage(int part, int total) =>
        total == 0 ? 0 : Math.Round(part * 100m / total, 2);

    private static int CompareByCycle(HistoryRecord a, HistoryRecord b)
    {
        var byDate = a.CycleStart.CompareTo(b.CycleStart);
        return byDate != 0 ? byDate : string.CompareOrdinal(a.ModuleCode, b.ModuleCode);
    }
}
