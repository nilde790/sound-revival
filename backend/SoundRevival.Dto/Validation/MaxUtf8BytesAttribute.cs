using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Text;

namespace SoundRevival.Dto.Validation;

/// <summary>
/// Limits a string by its UTF-8 byte count, not its character count:
/// one character takes 1 to 4 bytes.
/// </summary>
public sealed class MaxUtf8BytesAttribute : ValidationAttribute
{
    public int MaxBytes { get; }

    public MaxUtf8BytesAttribute(int maxBytes)
        : base("The field {0} must be at most {1} bytes long when encoded as UTF-8.")
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxBytes);
        MaxBytes = maxBytes;
    }

    public override bool IsValid(object? value)
    {
        // null is [Required]'s job.
        if (value is null)
        {
            return true;
        }

        // Applied to a non-string property: fail closed, so the mistake shows
        // up as a 400 in the first test instead of silently skipping the limit.
        if (value is not string text)
        {
            return false;
        }

        // Never throws: invalid UTF-16 (a lone surrogate) is encoded as U+FFFD.
        return Encoding.UTF8.GetByteCount(text) <= MaxBytes;
    }

    public override string FormatErrorMessage(string name)
    {
        return string.Format(CultureInfo.CurrentCulture, ErrorMessageString, name, MaxBytes);
    }
}
