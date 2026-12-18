using OasisBot.Manager.Services;
using Xunit;

namespace OasisBot.Manager.Tests;

public class PartyInputValidatorTests
{
    [Theory]
    [InlineData("1", 1)]
    [InlineData(" 140 ", 140)]
    [InlineData("0", 0)]
    public void Whole_numbers_are_parsed_with_invariant_rules(string text, int expected)
    {
        Assert.True(PartyInputValidator.TryParseWholeNumber(text, out var value));
        Assert.Equal(expected, value);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData(null)]
    [InlineData("1.5")]
    [InlineData("1,5")]
    [InlineData("abc")]
    [InlineData("2147483648")]
    public void Invalid_whole_numbers_are_rejected(string text)
    {
        Assert.False(PartyInputValidator.TryParseWholeNumber(text, out _));
    }

    [Fact]
    public void Name_lists_are_trimmed_and_empty_lines_are_ignored()
    {
        var values = PartyInputValidator.ParseNames(" Alice \r\n\r\n Bob\n  \nCharlie ");
        Assert.Equal(new[] { "Alice", "Bob", "Charlie" }, values);
    }

    [Theory]
    [InlineData("levelFrom", 1, null)]
    [InlineData("levelFrom", 0, "levelFrom must be between 1 and 140.")]
    [InlineData("levelTo", 141, "levelTo must be between 1 and 140.")]
    [InlineData("purpose", 0, null)]
    [InlineData("purpose", 3, null)]
    [InlineData("purpose", 4, "purpose must be between 0 and 3.")]
    [InlineData("missing", 1, "Unknown Party number: missing")]
    public void Number_rules_match_the_bridge(string name, int value, string? expected)
    {
        Assert.Equal(expected, PartyInputValidator.ValidateNumber(name, value));
    }

    [Fact]
    public void Level_pair_validation_rejects_reversed_levels()
    {
        Assert.Null(PartyInputValidator.ValidateLevels(1, 140));
        Assert.Equal("Minimum level cannot be greater than maximum level.", PartyInputValidator.ValidateLevels(140, 1));
    }

    [Theory]
    [InlineData("Alice", null)]
    [InlineData("Alice:Bob", "Buffing member names cannot contain ':' or ';'.")]
    [InlineData("Alice;Bob", "Buffing member names cannot contain ':' or ';'.")]
    [InlineData("", "Enter a character name of 1–64 characters without control characters.")]
    public void Buffing_member_names_protect_the_original_serialization(string name, string? expected)
    {
        Assert.Equal(expected, PartyInputValidator.ValidateMemberName(name, true));
    }

    [Fact]
    public void Text_and_list_validation_are_shared_with_the_bridge()
    {
        Assert.Equal("Unknown Party text setting: missing", PartyInputValidator.ValidateText("missing", "value"));
        Assert.Equal("The Default buffing group is required.", PartyInputValidator.ValidateList("buffGroups", new[] { "Hunting" }));
        Assert.NotNull(PartyInputValidator.ValidateList("commandAllowedPlayers", new[] { "Alice", "alice" }));
    }
}
