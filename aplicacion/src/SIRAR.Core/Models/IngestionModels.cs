namespace SIRAR.Core.Models;

public sealed record HistoricalGradeRow(
    int Line,
    string Carnet,
    int Cohort,
    string CareerCode,
    string CycleCode,
    string ModuleCode,
    decimal Grade,
    string Status);

public sealed record IngestionRejection(int Line, string Reason, string Content);

public sealed record HistoricalLoadResult(int LoadedFacts, int TotalFacts);

public sealed record IngestionSummary(
    int Id,
    string FileName,
    string? Username,
    DateTime CreatedAt,
    int TotalRows,
    int LoadedRows,
    int RejectedRows,
    int TotalFacts,
    long Milliseconds,
    IngestionRejection[] Rejections);

public sealed record IngestionColumn(string Name, string Description);

public sealed record IngestionTemplate(string FileName, IngestionColumn[] Columns, string[][] SampleRows);
