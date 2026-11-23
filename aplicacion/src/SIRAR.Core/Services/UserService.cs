using System.Text.RegularExpressions;
using SIRAR.Core.Abstractions;
using SIRAR.Core.Entities;
using SIRAR.Core.Enums;
using SIRAR.Core.Exceptions;
using SIRAR.Core.Models;

namespace SIRAR.Core.Services;

// user management rules: uniqueness, password policy, student link, admin safety
public sealed partial class UserService(
    IUserRepository userRepository,
    IStudentRepository studentRepository,
    IPasswordVerifier passwordVerifier)
{
    public const int DefaultPageSize = 15;
    public const int MinPasswordLength = 8;
    public static readonly string[] AssignableRoles = [Roles.Administrator, Roles.Coordinator, Roles.Student];

    public Task<UserPage> SearchAsync(string? search, string? role, int page, CancellationToken cancellationToken = default)
    {
        var normalizedRole = string.IsNullOrWhiteSpace(role) ? null : role.Trim().ToUpperInvariant();
        if (normalizedRole is not null && Array.IndexOf(AssignableRoles, normalizedRole) < 0)
        {
            normalizedRole = null;
        }

        var query = new UserQuery(search?.Trim(), normalizedRole, Math.Max(1, page), DefaultPageSize);
        return userRepository.SearchAsync(query, cancellationToken);
    }

    public Task<UserStats> GetStatsAsync(CancellationToken cancellationToken = default) =>
        userRepository.GetStatsAsync(cancellationToken);

    public async Task<UserListItem> GetAsync(int id, CancellationToken cancellationToken = default) =>
        await userRepository.GetItemAsync(id, cancellationToken) ?? throw new NotFoundException($"El usuario {id} no existe.");

    public async Task<UserListItem> CreateAsync(UserInput input, CancellationToken cancellationToken = default)
    {
        var username = NormalizeUsername(input.Username);
        var role = NormalizeRole(input.Role);
        ValidatePassword(input.Password, required: true);
        if (await userRepository.UsernameExistsAsync(username, null, cancellationToken))
        {
            throw new ConflictException($"El usuario {username} ya existe.");
        }

        var user = new User
        {
            Username = username,
            Role = role,
            StudentId = await ResolveStudentAsync(role, input.Carnet, null, cancellationToken),
            PasswordHash = passwordVerifier.Hash(input.Password!)
        };
        var id = await userRepository.AddAsync(user, cancellationToken);
        return await GetAsync(id, cancellationToken);
    }

    public async Task<UserListItem> UpdateAsync(int id, UserInput input, int? currentUserId, CancellationToken cancellationToken = default)
    {
        var user = await userRepository.GetByIdAsync(id, cancellationToken) ?? throw new NotFoundException($"El usuario {id} no existe.");
        var username = NormalizeUsername(input.Username);
        var role = NormalizeRole(input.Role);
        ValidatePassword(input.Password, required: false);

        if (await userRepository.UsernameExistsAsync(username, id, cancellationToken))
        {
            throw new ConflictException($"El usuario {username} ya existe.");
        }

        if (user.Role == Roles.Administrator && role != Roles.Administrator)
        {
            if (id == currentUserId) throw new BusinessRuleException("No puede quitarse el rol de administrador a sí mismo.");
            await EnsureNotLastAdministratorAsync(cancellationToken);
        }

        user.Username = username;
        user.Role = role;
        user.StudentId = await ResolveStudentAsync(role, input.Carnet, id, cancellationToken);
        if (!string.IsNullOrEmpty(input.Password))
        {
            user.PasswordHash = passwordVerifier.Hash(input.Password);
        }

        await userRepository.UpdateAsync(user, cancellationToken);
        return await GetAsync(id, cancellationToken);
    }

    public async Task ResetPasswordAsync(int id, string? password, CancellationToken cancellationToken = default)
    {
        var user = await userRepository.GetByIdAsync(id, cancellationToken) ?? throw new NotFoundException($"El usuario {id} no existe.");
        ValidatePassword(password, required: true);
        user.PasswordHash = passwordVerifier.Hash(password!);
        await userRepository.UpdateAsync(user, cancellationToken);
    }

    public async Task DeleteAsync(int id, int? currentUserId, CancellationToken cancellationToken = default)
    {
        var user = await userRepository.GetByIdAsync(id, cancellationToken) ?? throw new NotFoundException($"El usuario {id} no existe.");
        if (id == currentUserId)
        {
            throw new BusinessRuleException("No puede eliminar su propio usuario.");
        }

        if (user.Role == Roles.Administrator)
        {
            await EnsureNotLastAdministratorAsync(cancellationToken);
        }

        await userRepository.DeleteAsync(id, cancellationToken);
    }

    public static string? PasswordPolicyError(string? password, bool required)
    {
        if (string.IsNullOrEmpty(password)) return required ? "La contraseña es obligatoria." : null;
        if (password.Length < MinPasswordLength) return $"La contraseña requiere al menos {MinPasswordLength} caracteres.";
        if (!LetterPattern().IsMatch(password) || !DigitPattern().IsMatch(password)) return "La contraseña debe combinar letras y números.";
        return null;
    }

    private static void ValidatePassword(string? password, bool required)
    {
        var error = PasswordPolicyError(password, required);
        if (error is not null) throw new BusinessRuleException(error);
    }

    private static string NormalizeUsername(string? username)
    {
        var value = username?.Trim() ?? string.Empty;
        if (!UsernamePattern().IsMatch(value))
        {
            throw new BusinessRuleException("El usuario admite de 3 a 50 letras, números, punto, guion o guion bajo.");
        }

        return value;
    }

    private static string NormalizeRole(string? role)
    {
        var value = role?.Trim().ToUpperInvariant() ?? string.Empty;
        if (Array.IndexOf(AssignableRoles, value) < 0)
        {
            throw new BusinessRuleException("Rol no válido.");
        }

        return value;
    }

    // student accounts must point to an existing, unlinked student
    private async Task<int?> ResolveStudentAsync(string role, string? carnet, int? userId, CancellationToken cancellationToken)
    {
        if (role != Roles.Student)
        {
            return null;
        }

        if (string.IsNullOrWhiteSpace(carnet))
        {
            throw new BusinessRuleException("El rol estudiante requiere un carnet.");
        }

        var student = await studentRepository.GetByCarnetAsync(carnet.Trim(), cancellationToken)
            ?? throw new BusinessRuleException($"El carnet {carnet.Trim()} no existe.");
        if (await userRepository.StudentLinkedAsync(student.Id, userId, cancellationToken))
        {
            throw new ConflictException($"El carnet {student.Carnet} ya tiene un usuario asignado.");
        }

        return student.Id;
    }

    private async Task EnsureNotLastAdministratorAsync(CancellationToken cancellationToken)
    {
        if (await userRepository.CountByRoleAsync(Roles.Administrator, cancellationToken) <= 1)
        {
            throw new BusinessRuleException("Debe existir al menos un administrador.");
        }
    }

    [GeneratedRegex(@"^[A-Za-z0-9._-]{3,50}$")]
    private static partial Regex UsernamePattern();

    [GeneratedRegex(@"\p{L}")]
    private static partial Regex LetterPattern();

    [GeneratedRegex(@"\d")]
    private static partial Regex DigitPattern();
}
