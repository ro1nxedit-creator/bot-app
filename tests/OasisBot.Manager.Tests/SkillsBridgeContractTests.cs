using RSBot.Core.Bridge;
using Xunit;

namespace OasisBot.Manager.Tests;

public class SkillsBridgeContractTests
{
    [Theory]
    [InlineData(nameof(SkillsSettings.profileLoaded))]
    [InlineData(nameof(SkillsSettings.playerReady))]
    [InlineData(nameof(SkillsSettings.knownSkills))]
    [InlineData(nameof(SkillsSettings.attackLists))]
    [InlineData(nameof(SkillsSettings.buffs))]
    [InlineData(nameof(SkillsSettings.activeBuffs))]
    [InlineData(nameof(SkillsSettings.imbueSkillId))]
    [InlineData(nameof(SkillsSettings.resurrectionSkillId))]
    [InlineData(nameof(SkillsSettings.teleportSkillId))]
    [InlineData(nameof(SkillsSettings.lastActionError))]
    public void Skills_contract_contains_page_state_fields(string propertyName)
    {
        Assert.NotNull(typeof(SkillsSettings).GetProperty(propertyName));
    }

    [Fact]
    public void Skill_contract_contains_icon_key()
    {
        Assert.NotNull(typeof(SkillInfo).GetProperty(nameof(SkillInfo.iconKey)));
        Assert.NotNull(typeof(ActiveBuffInfo).GetProperty(nameof(ActiveBuffInfo.iconKey)));
    }

    [Fact]
    public void Skills_contract_preserves_original_ten_attack_lists()
    {
        Assert.Equal(10, SkillsBridgeContract.AttackRarities.Length);
        Assert.Equal(0, SkillsBridgeContract.AttackRarities[0].Index);
        Assert.Equal("generalParty", SkillsBridgeContract.AttackRarities[3].Key);
        Assert.Equal("strong", SkillsBridgeContract.AttackRarities[7].Key);
        Assert.Equal("event", SkillsBridgeContract.AttackRarities[9].Key);
    }

    [Theory]
    [InlineData(0, true)]
    [InlineData(7, true)]
    [InlineData(9, true)]
    [InlineData(10, false)]
    [InlineData(-1, false)]
    public void Attack_rarity_indexes_are_resolved(int index, bool expected)
    {
        Assert.Equal(expected, SkillsBridgeContract.TryGetAttackRarity(index, out _));
    }
}
