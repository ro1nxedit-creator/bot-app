using OasisBot.Manager.Services;
using Xunit;

namespace OasisBot.Manager.Tests;

public class ProtectionInputValidatorTests
{
    [Theory]
    [InlineData("0", true)]
    [InlineData("100", true)]
    [InlineData("-1", true)]
    [InlineData("1.5", false)]
    [InlineData("", false)]
    [InlineData("abc", false)]
    public void Whole_number_parsing_is_strict(string text, bool expected)
    {
        Assert.Equal(expected, ProtectionInputValidator.TryParseWholeNumber(text, out _));
    }

    [Theory]
    [InlineData("minHpPotionPercent", 1)]
    [InlineData("minHpPotionPercent", 100)]
    [InlineData("minMpPotionPercent", 1)]
    [InlineData("minMpPotionPercent", 100)]
    [InlineData("minPlayerHpVigorPercent", 1)]
    [InlineData("minPlayerMpVigorPercent", 100)]
    [InlineData("minSkillHpPercent", 1)]
    [InlineData("minSkillMpPercent", 100)]
    [InlineData("minPetHpPercent", 1)]
    [InlineData("minPetHgpPercent", 100)]
    public void Percentage_boundaries_are_accepted(string name, int value)
    {
        Assert.Null(ProtectionInputValidator.ValidateNumber(name, value));
    }

    [Theory]
    [InlineData("minHpPotionPercent", 0)]
    [InlineData("minHpPotionPercent", 101)]
    [InlineData("minMpPotionPercent", 0)]
    [InlineData("minSkillMpPercent", 101)]
    [InlineData("minPetHpPercent", 0)]
    [InlineData("minPetHgpPercent", 101)]
    public void Percentage_values_outside_range_are_rejected(string name, int value)
    {
        Assert.NotNull(ProtectionInputValidator.ValidateNumber(name, value));
    }

    [Theory]
    [InlineData("deadTimeoutSeconds", 1)]
    [InlineData("deadTimeoutSeconds", 600)]
    [InlineData("minHpPotionsLeft", 0)]
    [InlineData("minHpPotionsLeft", 9999)]
    [InlineData("minMpPotionsLeft", 0)]
    [InlineData("minMpPotionsLeft", 9999)]
    [InlineData("shardFatigueMinToDc", 0)]
    [InlineData("shardFatigueMinToDc", 300)]
    public void Town_boundaries_are_accepted(string name, int value)
    {
        Assert.Null(ProtectionInputValidator.ValidateNumber(name, value));
    }

    [Theory]
    [InlineData("deadTimeoutSeconds", 0)]
    [InlineData("deadTimeoutSeconds", 601)]
    [InlineData("minHpPotionsLeft", -1)]
    [InlineData("minHpPotionsLeft", 10000)]
    [InlineData("minMpPotionsLeft", -1)]
    [InlineData("shardFatigueMinToDc", -1)]
    [InlineData("shardFatigueMinToDc", 301)]
    public void Town_values_outside_range_are_rejected(string name, int value)
    {
        Assert.NotNull(ProtectionInputValidator.ValidateNumber(name, value));
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(3, 0)]
    [InlineData(0, 3)]
    [InlineData(1, 2)]
    [InlineData(2, 1)]
    public void Stat_split_up_to_three_is_accepted(int str, int intelligence)
    {
        Assert.Null(ProtectionInputValidator.ValidateStatSplit(str, intelligence));
    }

    [Theory]
    [InlineData(4, 0)]
    [InlineData(0, 4)]
    [InlineData(2, 2)]
    [InlineData(3, 1)]
    public void Stat_split_above_three_is_rejected(int str, int intelligence)
    {
        Assert.NotNull(ProtectionInputValidator.ValidateStatSplit(str, intelligence));
    }

    [Fact]
    public void Unknown_number_is_rejected()
    {
        Assert.NotNull(ProtectionInputValidator.ValidateNumber("unknown", 1));
    }
}
