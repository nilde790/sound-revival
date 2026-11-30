using SoundRevival.Dto.Validation;

namespace SoundRevival.UnitTests.Validation;

public class MaxUtf8BytesAttributeTests
{
    private const int MaxBytes = 72;

    // "é" is 2 bytes in UTF-8, the guitar emoji (U+1F3B8) is 4 bytes and 2 UTF-16 chars.
    private const string TwoByteChar = "é";
    private const string FourByteChar = "\U0001F3B8";

    private static string Repeat(string text, int count) => string.Concat(Enumerable.Repeat(text, count));

    public static TheoryData<string> WithinLimit =>
    [
        "",
        Repeat("a", 72),
        Repeat(TwoByteChar, 36),
        Repeat(FourByteChar, 18),
    ];

    // Each value has at most 72 characters (string.Length) but more than 72 bytes,
    // except the first: only a byte count rejects the multi-byte ones.
    public static TheoryData<string> OverLimit =>
    [
        Repeat("a", 73),
        Repeat(TwoByteChar, 37),
        Repeat(FourByteChar, 19),
        Repeat("a", 71) + TwoByteChar,
    ];

    [Theory]
    [MemberData(nameof(WithinLimit))]
    public void IsValid_AtMostMaxBytes_ReturnsTrue(string value)
    {
        var attribute = new MaxUtf8BytesAttribute(MaxBytes);

        Assert.True(attribute.IsValid(value));
    }

    [Theory]
    [MemberData(nameof(OverLimit))]
    public void IsValid_MoreThanMaxBytes_ReturnsFalse(string value)
    {
        var attribute = new MaxUtf8BytesAttribute(MaxBytes);

        Assert.False(attribute.IsValid(value));
    }

    [Fact]
    public void IsValid_NullValue_ReturnsTrue()
    {
        var attribute = new MaxUtf8BytesAttribute(MaxBytes);

        Assert.True(attribute.IsValid(null));
    }

    [Fact]
    public void IsValid_NonStringValue_ReturnsFalse()
    {
        var attribute = new MaxUtf8BytesAttribute(MaxBytes);

        Assert.False(attribute.IsValid(42));
    }

    [Fact]
    public void IsValid_LoneSurrogate_DoesNotThrow()
    {
        var attribute = new MaxUtf8BytesAttribute(MaxBytes);

        // Invalid UTF-16: encoded as U+FFFD (3 bytes), no exception (VAL-9).
        Assert.True(attribute.IsValid("\uD800"));
        Assert.False(attribute.IsValid(Repeat("\uD800", 25)));
    }

    [Fact]
    public void FormatErrorMessage_ContainsFieldNameAndLimit()
    {
        var attribute = new MaxUtf8BytesAttribute(MaxBytes);

        var message = attribute.FormatErrorMessage("Password");

        Assert.Contains("Password", message, StringComparison.Ordinal);
        Assert.Contains("72", message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Constructor_NonPositiveMaxBytes_Throws(int maxBytes)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new MaxUtf8BytesAttribute(maxBytes));
    }
}
