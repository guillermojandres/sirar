using Microsoft.AspNetCore.Identity;
using SIRAR.Core.Abstractions;
using SIRAR.Core.Entities;

namespace SIRAR.Infrastructure.Security;

// PBKDF2 via ASP.NET Core Identity
public sealed class PasswordVerifier : IPasswordVerifier
{
    private static readonly PasswordHasher<User> Hasher = new();

    public bool Verify(string passwordHash, string password)
    {
        try
        {
            return Hasher.VerifyHashedPassword(new User(), passwordHash, password) != PasswordVerificationResult.Failed;
        }
        catch (FormatException)
        {
            return false;
        }
    }

    public string Hash(string password) => HashPassword(password);

    public static string HashPassword(string password) => Hasher.HashPassword(new User(), password);
}
