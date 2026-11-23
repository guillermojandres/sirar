using SIRAR.Core.Structures;

namespace SIRAR.Core.Models;

public sealed record ReportMeta(string Title, string Subtitle, DateTime GeneratedAt, string GeneratedBy);

public enum IndicatorSection
{
    All,
    Approval,
    Cohorts,
    Bottlenecks,
    Activity
}

public sealed record IndicatorsReport(
    ReportMeta Meta,
    IndicatorSection Section,
    DashboardKpis Kpis,
    ApprovalRateRow[] ApprovalRates,
    CohortAverageRow[] CohortAverages,
    BottleneckRow[] Bottlenecks,
    ModuleActivity[] ModuleActivity);

public sealed record StudentRecordReport(ReportMeta Meta, CurriculumMap Map, HistoryRecord[] History, AlertView[] Alerts, string RiskLevel);

public sealed record AlertsReport(ReportMeta Meta, DashboardKpis Kpis, AlertView[] Queue, AlertView[] Attended);

public sealed record IngestionReport(ReportMeta Meta, IngestionSummary Summary);

public sealed record BenchmarkReport(ReportMeta Meta, BenchmarkRow[] Rows);

public sealed record ReportFile(string FileName, byte[] Content);
