using System.ComponentModel.DataAnnotations;

namespace SoundRevival.Dto.Validation;

public sealed class MaxDecimalPlacesAttribute : ValidationAttribute
{
    public int MaxDecimalPlaces { get; }

    public MaxDecimalPlacesAttribute(int maxDecimalPlaces)
    {
        MaxDecimalPlaces = maxDecimalPlaces;
    }

    public override bool IsValid(object? value)
    {
        // null is [Required]'s job.
        if (value is null)
        {
            return true;
        }

        // Applied to a non-decimal property: fail closed (same rule as MaxUtf8BytesAttribute).
        if (value is not decimal number)
        {
            return false;
        }

        return Math.Round(number, MaxDecimalPlaces) == number;
    }
}
