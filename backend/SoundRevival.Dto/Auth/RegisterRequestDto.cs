using System.ComponentModel.DataAnnotations;
using SoundRevival.Dto.Constants;
using SoundRevival.Dto.Validation;

namespace SoundRevival.Dto.Auth;

public class RegisterRequestDto
{
    [Required]
    [StringLength(255)]
    [EmailAddress]
    public string Email { get; set; } = string.Empty;

    // The upper bound is in UTF-8 bytes, not characters (BCrypt limit, see PasswordRules).
    // No [StringLength] maximum: it would only duplicate the error for long ASCII input.
    [Required]
    [MinLength(PasswordRules.MinLength)]
    [MaxUtf8Bytes(PasswordRules.MaxBytes)]
    public string Password { get; set; } = string.Empty;

    [Required]
    [StringLength(100, MinimumLength = 1)]
    public string DisplayName { get; set; } = string.Empty;
}
