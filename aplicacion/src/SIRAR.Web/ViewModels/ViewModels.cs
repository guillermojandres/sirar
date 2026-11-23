using System.ComponentModel.DataAnnotations;
using SIRAR.Core.Entities;
using SIRAR.Core.Models;
using SIRAR.Core.Services;

namespace SIRAR.Web.ViewModels;

public sealed record PageHeaderModel(string Title, string? Subtitle = null, string? Icon = null, string? PdfUrl = null);

public sealed record StatCardModel(string Label, string Value, string Icon, string Tone = "primary", string? Hint = null);

public sealed record EmptyStateModel(string Title, string Message, string Icon = "bi-inbox");

public sealed record PasswordFieldModel(string Id, string Name, string Label, bool ShowRules = true, string Autocomplete = "new-password", string CssClass = "");

public sealed class LoginViewModel
{
    [Required(ErrorMessage = "Ingrese su usuario.")]
    public string Username { get; set; } = string.Empty;

    [Required(ErrorMessage = "Ingrese su contraseña.")]
    [DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;

    public string? ReturnUrl { get; set; }
}

public sealed class ChangePasswordViewModel
{
    [Required(ErrorMessage = "Ingrese su contraseña actual.")]
    [DataType(DataType.Password)]
    public string CurrentPassword { get; set; } = string.Empty;

    [Required(ErrorMessage = "Ingrese la nueva contraseña.")]
    [DataType(DataType.Password)]
    public string NewPassword { get; set; } = string.Empty;

    [Required(ErrorMessage = "Confirme la nueva contraseña.")]
    [DataType(DataType.Password)]
    public string ConfirmPassword { get; set; } = string.Empty;

    public bool Required { get; set; }
}

public sealed record StudentDashboardViewModel(StudentProgress Progress, AlertView[] Alerts, string RiskLevel);

public sealed record CurriculumViewModel(CurriculumMap Map, bool IsStaffView);

public sealed record SimulatorViewModel(StudentProgress Progress, ModuleStatus[] Available, ModuleStatus[] AllModules, SimulationResult State);

public sealed record HistoryViewModel(StudentProgress Progress, HistoryRecord[] Records);

public sealed record CoordinatorDashboardViewModel(
    DashboardKpis Kpis,
    StudentRisk[] Ranking,
    AlertView? Front,
    int QueueCount,
    StudentIndexStats IndexStats);

public sealed record AlertQueueViewModel(AlertView? Front, AlertView[] Queue, AlertView[] Attended);

public sealed record StudentSearchViewModel(string? Query, StudentSummary[] Results, StudentIndexStats Stats, bool Searched);

public sealed record StudentDetailViewModel(CurriculumMap Map, HistoryRecord[] History, AlertView[] Alerts);

public sealed class ModuleFormModel
{
    [Required(ErrorMessage = "El código es obligatorio."), StringLength(15)]
    public string Code { get; set; } = string.Empty;

    [Required(ErrorMessage = "El nombre es obligatorio."), StringLength(150)]
    public string Name { get; set; } = string.Empty;

    [Range(1, 10, ErrorMessage = "Entre 1 y 10 UV.")]
    public int Credits { get; set; } = 4;

    [Range(1, 12, ErrorMessage = "Entre 1 y 12.")]
    public int SuggestedCycle { get; set; } = 1;
}

public sealed record ModulesViewModel(Module[] Modules, CurriculumEdge[] Edges);

public sealed record PrerequisitesViewModel(Module[] Modules, CurriculumEdge[] Edges, bool HasCycle);

public sealed record ParametersViewModel(SystemParameter[] Parameters, bool CanEdit);


public sealed record NavItem(string Label, string Icon, string Controller, string Action, string? AlternateAction = null)
{
    public string[] Actions => AlternateAction is null ? [Action] : [Action, AlternateAction];
}

public sealed record ImportRule(string Icon, string Label);

// import modal
public sealed record ImportModalModel(
    string Id,
    string Title,
    string Subtitle,
    string Icon,
    string UploadUrl,
    string TemplateUrl,
    string HistoryUrl,
    string ReportUrlTemplate,
    IngestionColumn[] Columns,
    ImportRule[] Rules,
    string[] Limits,
    string Accept = ".csv,text/csv");

public sealed record UsersViewModel(UserPage Page, UserStats Stats, string? Search, string? Role, int? CurrentUserId);

// pager
public sealed record PaginationModel(int Page, int TotalPages, int Total, Func<int, string> UrlFor);
