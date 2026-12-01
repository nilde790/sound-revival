using System.Text;
using SoundRevival.Core.Interfaces;

namespace SoundRevival.Infrastructure.Services;

public sealed class BCryptPasswordHasher : IPasswordHasher
{
    // A property of the algorithm, not an API rule: BCrypt ignores every byte
    // after the 72nd. The API limit (PasswordRules.MaxBytes) must not exceed it.
    public const int MaxPasswordBytes = 72;

    // A real BCrypt hash with the default work factor, so verifying against it costs the
    // same as verifying a stored user's hash. Its password is irrelevant: nothing compares
    // the result.
    private readonly string _dummyHash;

    // Costs ~100 ms (one BCrypt hash) per instance: AddInfrastructure creates the single
    // instance at startup, so no request, with a known email or not, pays for it.
    public BCryptPasswordHasher()
    {
        _dummyHash = BCrypt.Net.BCrypt.HashPassword("dummy-password");
    }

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

    public void VerifyAgainstDummyHash(string password)
    {
        // Same code path as a real login, 72-byte check included: a long password
        // returns early here exactly as it does for a known email.
        _ = VerifyPassword(password, _dummyHash);
    }

    private static bool ExceedsMaxBytes(string password)
    {
        return Encoding.UTF8.GetByteCount(password) > MaxPasswordBytes;
    }
}
