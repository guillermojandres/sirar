using SIRAR.Core.Enums;

namespace SIRAR.Web.ViewModels;

public static class UiText
{
    public static string StateLabel(ModuleState state) => state switch
    {
        ModuleState.Approved => "Aprobado",
        ModuleState.InProgress => "Cursando",
        ModuleState.Pending => "Pendiente",
        ModuleState.Available => "Disponible",
        _ => "Bloqueado"
    };

    public static string StateKey(ModuleState state) => state switch
    {
        ModuleState.Approved => "approved",
        ModuleState.InProgress => "in-progress",
        ModuleState.Pending => "pending",
        ModuleState.Available => "available",
        _ => "blocked"
    };

    public static string StateIcon(ModuleState state) => state switch
    {
        ModuleState.Approved => "bi-check-circle-fill",
        ModuleState.InProgress => "bi-hourglass-split",
        ModuleState.Pending => "bi-arrow-repeat",
        ModuleState.Available => "bi-unlock-fill",
        _ => "bi-lock-fill"
    };

    public static string RiskKey(string? level) => level switch
    {
        RiskLevel.High => "high",
        RiskLevel.Medium => "medium",
        _ => "low"
    };

    public static string RiskLabel(string? level) => level switch
    {
        RiskLevel.High => "Alto",
        RiskLevel.Medium => "Medio",
        _ => "Bajo"
    };

    public static string RiskIcon(string? level) => level switch
    {
        RiskLevel.High => "bi-exclamation-octagon-fill",
        RiskLevel.Medium => "bi-exclamation-triangle-fill",
        _ => "bi-shield-check"
    };

    public static string RuleLabel(string rule) => rule.Trim() switch
    {
        AlertRules.Blocking => "R4 Bloqueo",
        AlertRules.Progress => "R5 Avance",
        AlertRules.Activity => "R6 Actividad",
        var other => other
    };

    public static string RoleLabel(string? role) => role switch
    {
        Roles.Administrator => "Administrador",
        Roles.Coordinator => "Coordinador",
        Roles.Student => "Estudiante",
        _ => string.Empty
    };

    public static string RoleKey(string? role) => role switch
    {
        Roles.Administrator => "admin",
        Roles.Coordinator => "coordinator",
        _ => "student"
    };

    public static string RoleIcon(string? role) => role switch
    {
        Roles.Administrator => "bi-shield-lock",
        Roles.Coordinator => "bi-person-workspace",
        _ => "bi-mortarboard"
    };

    public static string Initials(string text)
    {
        var parts = text.Split([' ', '.', '_', '-'], StringSplitOptions.RemoveEmptyEntries);
        return parts.Length switch
        {
            0 => "?",
            1 => parts[0][..Math.Min(2, parts[0].Length)].ToUpperInvariant(),
            _ => string.Concat(char.ToUpperInvariant(parts[0][0]), char.ToUpperInvariant(parts[1][0]))
        };
    }

    public static string Grade(decimal? grade) => grade.HasValue ? grade.Value.ToString("0.00") : "—";

    public static string Date(DateTime? date) => date.HasValue ? date.Value.ToString("dd/MM/yyyy HH:mm") : "—";
}
