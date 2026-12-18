using RSBot.Core.Bridge;
using Xunit;

namespace OasisBot.Manager.Tests;

public class ProtectionBridgeContractTests
{
    [Fact]
    public void Protection_options_cover_the_original_configuration()
    {
        Assert.Equal(26, ProtectionBridgeContract.OptionNames.Length);
        Assert.Equal(ProtectionBridgeContract.OptionNames.Length, ProtectionBridgeContract.OptionNames.Distinct().Count());
        foreach (var name in ProtectionBridgeContract.OptionNames)
            Assert.NotNull(typeof(ProtectionSettings).GetProperty(name));
    }

    [Fact]
    public void Protection_numbers_cover_the_original_configuration()
    {
        Assert.Equal(14, ProtectionBridgeContract.NumberRules.Length);
        Assert.Equal(ProtectionBridgeContract.NumberRules.Length, ProtectionBridgeContract.NumberRules.Select(rule => rule.Name).Distinct().Count());
        foreach (var rule in ProtectionBridgeContract.NumberRules)
            Assert.NotNull(typeof(ProtectionSettings).GetProperty(rule.Name));
    }

    [Theory]
    [InlineData("minHpPotionPercent", 1, 100)]
    [InlineData("minMpPotionPercent", 1, 100)]
    [InlineData("minPlayerHpVigorPercent", 1, 100)]
    [InlineData("minPlayerMpVigorPercent", 1, 100)]
    [InlineData("minSkillHpPercent", 1, 100)]
    [InlineData("minSkillMpPercent", 1, 100)]
    [InlineData("minPetHpPercent", 1, 100)]
    [InlineData("minPetHgpPercent", 1, 100)]
    [InlineData("deadTimeoutSeconds", 1, 600)]
    [InlineData("minHpPotionsLeft", 0, 9999)]
    [InlineData("minMpPotionsLeft", 0, 9999)]
    [InlineData("pointsToStr", 0, 3)]
    [InlineData("pointsToInt", 0, 3)]
    [InlineData("shardFatigueMinToDc", 0, 300)]
    public void Protection_number_boundaries_match_the_contract(string name, int minimum, int maximum)
    {
        Assert.True(ProtectionBridgeContract.TryGetNumberRule(name, out var rule));
        Assert.NotNull(rule);
        Assert.Equal(minimum, rule.Minimum);
        Assert.Equal(maximum, rule.Maximum);
        Assert.Null(ProtectionBridgeContract.ValidateNumber(name, minimum));
        Assert.Null(ProtectionBridgeContract.ValidateNumber(name, maximum));
        Assert.NotNull(ProtectionBridgeContract.ValidateNumber(name, minimum - 1));
        Assert.NotNull(ProtectionBridgeContract.ValidateNumber(name, maximum + 1));
    }

    [Fact]
    public void Protection_number_validation_rejects_fractions_and_unknown_names()
    {
        Assert.Equal("Enter a whole number.", ProtectionBridgeContract.ValidateNumber("minHpPotionPercent", 50.5m));
        Assert.Equal("Unknown Protection number: missing", ProtectionBridgeContract.ValidateNumber("missing", 1));
    }

    [Theory]
    [InlineData("hp")]
    [InlineData("mp")]
    [InlineData("badStatus")]
    public void Protection_skill_selections_are_defined(string name)
    {
        Assert.Contains(name, ProtectionBridgeContract.SkillNames);
    }

    [Fact]
    public void Protection_commands_are_defined()
    {
        Assert.Equal("getProtection", BridgeCommands.GetProtection);
        Assert.Equal("setProtection", BridgeCommands.SetProtection);
        Assert.Equal("setProtectionNumber", BridgeCommands.SetProtectionNumber);
        Assert.Equal("setProtectionSkill", BridgeCommands.SetProtectionSkill);
        Assert.Equal("protectionAction", BridgeCommands.ProtectionAction);
        Assert.NotNull(typeof(BridgeResponse).GetProperty(nameof(BridgeResponse.protection)));
    }
}
