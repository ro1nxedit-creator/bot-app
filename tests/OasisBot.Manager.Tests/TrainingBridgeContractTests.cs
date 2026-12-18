using RSBot.Core.Bridge;
using Xunit;

namespace OasisBot.Manager.Tests;

public class TrainingBridgeContractTests
{
    [Theory]
    [InlineData(nameof(TrainingSettings.profileLoaded))]
    [InlineData(nameof(TrainingSettings.playerReady))]
    [InlineData(nameof(TrainingSettings.areas))]
    [InlineData(nameof(TrainingSettings.avoidance))]
    [InlineData(nameof(TrainingSettings.walkbackFile))]
    [InlineData(nameof(TrainingSettings.attackWeakerFirst))]
    [InlineData(nameof(TrainingSettings.dontFollowMobs))]
    [InlineData(nameof(TrainingSettings.lastActionError))]
    public void Training_contract_contains_page_state_fields(string propertyName)
    {
        Assert.NotNull(typeof(TrainingSettings).GetProperty(propertyName));
    }

    [Fact]
    public void Training_contract_preserves_original_rarity_rows()
    {
        Assert.Equal(10, TrainingBridgeContract.Avoidance.Length);
        Assert.Equal("unique", TrainingBridgeContract.Avoidance[6].Key);
        Assert.Equal(RSBot.Core.Objects.MonsterRarity.Unique | RSBot.Core.Objects.MonsterRarity.Unique2,
            TrainingBridgeContract.Avoidance[6].Rarity);
    }

    [Fact]
    public void Rarity_ids_are_not_bit_flags()
    {
        var general = RSBot.Core.Objects.MonsterRarity.General;
        var giant = RSBot.Core.Objects.MonsterRarity.Giant;
        var uniqueRow = RSBot.Core.Objects.MonsterRarity.Unique | RSBot.Core.Objects.MonsterRarity.Unique2;
        Assert.True(TrainingBridgeContract.MatchesStoredRarity(general, general));
        Assert.False(TrainingBridgeContract.MatchesStoredRarity(giant, general));
        Assert.False(TrainingBridgeContract.MatchesStoredRarity(general, giant));
        Assert.True(TrainingBridgeContract.MatchesStoredRarity(uniqueRow, uniqueRow));
        Assert.False(TrainingBridgeContract.MatchesStoredRarity(RSBot.Core.Objects.MonsterRarity.Unique, uniqueRow));
        Assert.True(TrainingBridgeContract.MatchesMonster(uniqueRow, RSBot.Core.Objects.MonsterRarity.Unique));
        Assert.True(TrainingBridgeContract.MatchesMonster(uniqueRow, RSBot.Core.Objects.MonsterRarity.Unique2));
        Assert.False(TrainingBridgeContract.MatchesMonster(RSBot.Core.Objects.MonsterRarity.Event, giant));
        Assert.False(TrainingBridgeContract.MatchesMonster(giant, RSBot.Core.Objects.MonsterRarity.Champion));
    }

    [Theory]
    [InlineData("general", true)]
    [InlineData("championParty", true)]
    [InlineData("event", true)]
    [InlineData("missing", false)]
    public void Avoidance_keys_are_resolved(string key, bool expected)
    {
        Assert.Equal(expected, TrainingBridgeContract.TryGetAvoidance(key, out _));
    }

    [Theory]
    [InlineData("none", true)]
    [InlineData("avoid", true)]
    [InlineData("prefer", true)]
    [InlineData("berserk", true)]
    [InlineData("invalid", false)]
    public void Avoidance_behaviors_are_validated(string behavior, bool expected)
    {
        Assert.Equal(expected, TrainingBridgeContract.IsValidBehavior(behavior));
    }
}
