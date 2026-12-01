using SoundRevival.Dto.Constants;
using SoundRevival.Infrastructure.Services;

namespace SoundRevival.UnitTests.Services;

public class BCryptPasswordHasherTests
{
    [Fact]
    public void VerifyPassword_SamePasswordAsHashed_ReturnsTrue()
    {
        var hasher = new BCryptPasswordHasher();
        var hash = hasher.HashPassword("secret");

        var result = hasher.VerifyPassword("secret", hash);

        Assert.True(result);
    }

    [Fact]
    public void VerifyPassword_DifferentPassword_ReturnsFalse()
    {
        var hasher = new BCryptPasswordHasher();
        var hash = hasher.HashPassword("secret");

        var result = hasher.VerifyPassword("wrong secret", hash);

        Assert.False(result);
    }

    [Fact]
    public void HashPassword_SamePasswordTwice_ProducesDifferentHashes()
    {
        var hasher = new BCryptPasswordHasher();
        var hash1 = hasher.HashPassword("secret");
        var hash2 = hasher.HashPassword("secret");

        Assert.NotEqual(hash1, hash2);
        // Different hashes (random salt), yet both verify: the salt is stored inside the hash.
        Assert.True(hasher.VerifyPassword("secret", hash1));
        Assert.True(hasher.VerifyPassword("secret", hash2));
    }

    // ---------- 72-byte limit (C16) ----------

    private static readonly string PasswordAtMaxBytes = string.Concat(Enumerable.Repeat("é", 36)); // 72 bytes

    [Fact]
    public void VerifyPassword_PasswordAtMaxBytes_ReturnsTrue()
    {
        var hasher = new BCryptPasswordHasher();
        var hash = hasher.HashPassword(PasswordAtMaxBytes);

        var result = hasher.VerifyPassword(PasswordAtMaxBytes, hash);

        Assert.True(result);
    }

    [Fact]
    public void VerifyPassword_CorrectPasswordPlusSuffix_ReturnsFalse()
    {
        var hasher = new BCryptPasswordHasher();
        var hash = hasher.HashPassword(PasswordAtMaxBytes);

        // BCrypt alone returns true here: it ignores everything after byte 72.
        var result = hasher.VerifyPassword(PasswordAtMaxBytes + "x", hash);

        Assert.False(result);
    }

    [Fact]
    public void HashPassword_OverMaxBytes_ThrowsArgumentException()
    {
        var hasher = new BCryptPasswordHasher();
        var password = new string('a', 71) + "é"; // 72 chars, 73 bytes

        Assert.Throws<ArgumentException>(() => hasher.HashPassword(password));
    }

    [Fact]
    public void PasswordRules_MaxBytes_DoesNotExceedBCryptLimit()
    {
        // The API may be stricter than BCrypt, never looser.
        Assert.InRange(PasswordRules.MaxBytes, 1, BCryptPasswordHasher.MaxPasswordBytes);
    }

    // ---------- dummy verification (C8) ----------
    // Timing can't be asserted reliably in a unit test; what can break is an exception,
    // which login would turn into a 500 for unknown emails only (an enumeration oracle).

    [Fact]
    public void VerifyAgainstDummyHash_NormalPassword_DoesNotThrow()
    {
        var hasher = new BCryptPasswordHasher();

        // Fails if the dummy hash is not a valid BCrypt hash (SaltParseException).
        var exception = Record.Exception(() => hasher.VerifyAgainstDummyHash("secret"));

        Assert.Null(exception);
    }

    [Fact]
    public void VerifyAgainstDummyHash_OverMaxBytes_DoesNotThrow()
    {
        var hasher = new BCryptPasswordHasher();

        // A known email answers 401 for this password: an unknown one must too.
        var exception = Record.Exception(() => hasher.VerifyAgainstDummyHash(PasswordAtMaxBytes + "x"));

        Assert.Null(exception);
    }
}
