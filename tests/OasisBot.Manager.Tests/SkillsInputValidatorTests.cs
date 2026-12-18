using OasisBot.Manager.Services;
using Xunit;

namespace OasisBot.Manager.Tests;

public class SkillsInputValidatorTests
{
    [Theory]
    [InlineData("resDelaySeconds", 1, true)]
    [InlineData("resDelaySeconds", 300, true)]
    [InlineData("resDelaySeconds", 0, false)]
    [InlineData("resDelaySeconds", 301, false)]
    [InlineData("resRadius", 1, true)]
    [InlineData("resRadius", 100, true)]
    [InlineData("resRadius", 101, false)]
    [InlineData("masteryGap", 0, true)]
    [InlineData("masteryGap", 9, true)]
    [InlineData("masteryGap", 10, false)]
    [InlineData("unknown", 1, false)]
    public void Skills_numbers_match_original_ranges(string name, int value, bool valid)
    {
        Assert.Equal(valid, SkillsInputValidator.ValidateNumber(name, value) == null);
    }

    [Theory]
    [InlineData("12", true)]
    [InlineData("-1", false)]
    [InlineData("1.5", false)]
    [InlineData("", false)]
    public void Whole_numbers_are_parsed_without_fractional_values(string text, bool expected)
    {
        Assert.Equal(expected, SkillsInputValidator.TryParseWholeNumber(text, out _));
    }

    [Fact]
    public void Skill_lists_reject_nulls_duplicates_zero_and_excessive_entries()
    {
        Assert.NotNull(SkillsInputValidator.ValidateSkillList(null));
        Assert.NotNull(SkillsInputValidator.ValidateSkillList(new uint[] { 0 }));
        Assert.NotNull(SkillsInputValidator.ValidateSkillList(new uint[] { 1, 1 }));
        Assert.NotNull(SkillsInputValidator.ValidateSkillList(System.Linq.Enumerable.Range(1, 101).Select(id => (uint)id).ToArray()));
        Assert.Null(SkillsInputValidator.ValidateSkillList(new uint[] { 1, 2, 3 }));
    }
}
