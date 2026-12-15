using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace HarbourOps.Api.Auth;

/// <summary>
/// The single admin account, read from configuration (environment variables in Docker:
/// Admin__Username and Admin__PasswordHash). Only a salted hash of the password is stored,
/// never the password itself.
/// </summary>
public sealed class AdminOptions
{
    public string Username { get; set; } = "";
    public string PasswordHash { get; set; } = "";

    public bool IsConfigured => Username.Length > 0 && PasswordHash.Length > 0;
}

public interface IAdminAuthenticator
{
    bool IsConfigured { get; }
    bool Validate(string username, string password);
}

public sealed class AdminAuthenticator(IOptions<AdminOptions> options, ILogger<AdminAuthenticator> log) : IAdminAuthenticator
{
    // PBKDF2 with a random salt and many iterations (ASP.NET Core Identity's V3 format).
    private static readonly PasswordHasher<string> Hasher = new();

    public bool IsConfigured => options.Value.IsConfigured;

    public static string HashPassword(string password) => Hasher.HashPassword("admin", password);

    public bool Validate(string username, string password)
    {
        var o = options.Value;
        if (!o.IsConfigured) return false;

        // Compare in constant time, and always run the slow hash check even when the
        // username is wrong, so response timing doesn't reveal which part was wrong.
        // Usernames are case-insensitive and trimmed (phones often capitalize the first letter).
        var userOk = CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(username.Trim().ToLowerInvariant()),
            Encoding.UTF8.GetBytes(o.Username.Trim().ToLowerInvariant()));
        bool passwordOk;
        try
        {
            passwordOk = Hasher.VerifyHashedPassword(o.Username, o.PasswordHash.Trim(), password)
                         != PasswordVerificationResult.Failed;
        }
        catch (FormatException)
        {
            log.LogError("Admin:PasswordHash is not a valid hash. Generate one with the hash-password command.");
            return false;
        }
        return userOk && passwordOk;
    }
}
