namespace SIRAR.Core.Models;

public sealed record UserListItem(
    int Id,
    string Username,
    string Role,
    int? StudentId,
    string? Carnet,
    string DisplayName,
    int? Cohort,
    bool MustChangePassword);

public sealed record UserQuery(string? Search, string? Role, int Page, int PageSize);

public sealed record UserPage(UserListItem[] Items, int Total, int Page, int PageSize)
{
    public int TotalPages => PageSize == 0 ? 0 : (Total + PageSize - 1) / PageSize;
}

public sealed record UserStats(int Total, int Administrators, int Coordinators, int Students);

public sealed record UserInput(string Username, string Role, string? Carnet, string? Password);
