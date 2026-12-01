namespace SoundRevival.Dto.Constants;

public static class PasswordRules
{
    public const int MinLength = 8;

    // BCrypt reads only the first 72 bytes of its input: a longer password
    // would be silently truncated, so the API contract stops at 72 UTF-8 bytes.
    // Must not exceed BCryptPasswordHasher.MaxPasswordBytes (checked by a unit test).
    public const int MaxBytes = 72;
}
