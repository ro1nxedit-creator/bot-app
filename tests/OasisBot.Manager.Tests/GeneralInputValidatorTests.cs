using OasisBot.Manager.Services;
using Xunit;

namespace OasisBot.Manager.Tests;

public class GeneralInputValidatorTests
{
    [Theory]
    [InlineData("1", true)]
    [InlineData("60", true)]
    [InlineData("0", true)]
    [InlineData("1.5", false)]
    [InlineData("-1", false)]
    [InlineData("", false)]
    [InlineData("abc", false)]
    public void TryParseWholeNumber_accepts_only_unsigned_whole_numbers(string text, bool expected)
    {
        Assert.Equal(expected, GeneralInputValidator.TryParseWholeNumber(text, out _));
    }

    [Theory]
    [InlineData("loginDelay", 1, true)]
    [InlineData("loginDelay", 60, true)]
    [InlineData("loginDelay", 0, false)]
    [InlineData("loginDelay", 61, false)]
    [InlineData("waitAfterDc", 1, true)]
    [InlineData("waitAfterDc", 10, true)]
    [InlineData("waitAfterDc", 11, false)]
    [InlineData("queueLeft", 0, true)]
    [InlineData("queueLeft", 9999, true)]
    [InlineData("queueLeft", 10000, false)]
    public void ValidateNumber_enforces_original_ranges(string name, decimal value, bool valid)
    {
        Assert.Equal(valid, GeneralInputValidator.ValidateNumber(name, value) is null);
    }

    [Fact]
    public void ValidateNumber_rejects_unknown_names()
    {
        Assert.NotNull(GeneralInputValidator.ValidateNumber("notASetting", 1));
    }
}
