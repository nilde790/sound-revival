using System.Text;
using SoundRevival.Core.Interfaces;

namespace SoundRevival.Infrastructure.Services;

public sealed class BCryptPasswordHasher : IPasswordHasher
{
    // A property of the algorithm, not an API rule: BCrypt ignores every byte
    // after the 72nd. The API limit (PasswordRules.MaxBytes) must not exceed it.
    public const int MaxPasswordBytes = 72;

    public string HashPassword(string password)
    {
        // Callers validate the length first (RegisterRequestDto): reaching this is a bug,
        // and hashing anyway would silently store a truncated password.
        if (ExceedsMaxBytes(password))
        {
            throw new ArgumentException(
                $"Password exceeds {MaxPasswordBytes} UTF-8 bytes, which BCrypt would truncate.",
                nameof(password));
        }

        return BCrypt.Net.BCrypt.HashPassword(password);
    }

    public bool VerifyPassword(string password, string passwordHash)
    {
        // No stored password is longer than the limit, so a longer input can't be correct;
        // without this check BCrypt would accept the right password followed by any suffix.
        if (ExceedsMaxBytes(password))
        {
            return false;
        }

        return BCrypt.Net.BCrypt.Verify(password, passwordHash);
    }

    private static bool ExceedsMaxBytes(string password)
    {
        return Encoding.UTF8.GetByteCount(password) > MaxPasswordBytes;
    }
}
