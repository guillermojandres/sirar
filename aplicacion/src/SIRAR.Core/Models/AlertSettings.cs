namespace SIRAR.Core.Models;

public sealed record AlertSettings(
    decimal MinimumGrade,
    int BlockingThreshold,
    decimal ProgressPercentage,
    int ActivityThreshold,
    int ActivityWeeks,
    int MediumRiskRules,
    int HighRiskRules)
{
    public static AlertSettings Default => new(7.0m, 3, 70m, 60, 4, 1, 2);
}
