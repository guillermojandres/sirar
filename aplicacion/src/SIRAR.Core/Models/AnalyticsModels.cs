namespace SIRAR.Core.Models;

public sealed record ApprovalRateRow(string Code, string Name, int Total, int Approved, int Failed, decimal ApprovalRate);

public sealed record CohortAverageRow(int Cohort, string CycleCode, decimal Average, int Total);

public sealed record BottleneckRow(string Code, string Name, int Dependents, int Total, decimal FailureRate, decimal Score);

public sealed record DashboardKpis(int Students, int Modules, int Facts, decimal ApprovalRate, int PendingAlerts, int HighRiskAlerts);

public sealed record EtlResult(int Careers, int Cycles, int Modules, int Students, int OltpFacts, int CsvRows, int CsvRejected, int TotalFacts, long Milliseconds);
