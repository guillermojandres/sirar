namespace SIRAR.Core.Enums;

public static class AlertRules
{
    public const string Blocking = "R4_BLOQUEO";
    public const string Progress = "R5_AVANCE";
    public const string Activity = "R6_ACTIVIDAD";
}

public static class AlertStatus
{
    public const string Pending = "PENDIENTE";
    public const string Attended = "ATENDIDA";
}

public static class RiskLevel
{
    public const string Low = "BAJO";
    public const string Medium = "MEDIO";
    public const string High = "ALTO";

    public static int Weight(string level) => level switch
    {
        High => 2,
        Medium => 1,
        _ => 0
    };
}
