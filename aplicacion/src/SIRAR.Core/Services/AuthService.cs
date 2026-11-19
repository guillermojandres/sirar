using SIRAR.Core.Abstractions;
using SIRAR.Core.Models;

namespace SIRAR.Core.Services;

public sealed class AuthService(IUserRepository userRepository, IPasswordVerifier passwordVerifier)
{
    public async Task<UserAccount?> AuthenticateAsync(string username, string password, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(username) || string.IsNullOrEmpty(password))
        {
            return null;
        }

        var account = await userRepository.GetByUsernameAsync(username.Trim(), cancellationToken);
        if (account is null || !passwordVerifier.Verify(account.PasswordHash, password))
        {
            return null;
        }

        return account;
    }
}
