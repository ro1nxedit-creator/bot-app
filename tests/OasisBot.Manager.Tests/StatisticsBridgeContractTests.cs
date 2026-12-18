using RSBot.Core.Bridge;
using Xunit;

namespace OasisBot.Manager.Tests;

public class StatisticsBridgeContractTests
{
    [Theory]
    [InlineData(1100, 1000, 1000, true)]
    [InlineData(1999, 1000, 1000, true)]
    [InlineData(2000, 1999, 1000, false)]
    [InlineData(1000, 1100, 1000, false)]
    [InlineData(1000, 1000, 0, false)]
    public void Sampling_reuses_values_only_in_the_same_second(long current, long previous, long frequency, bool expected)
    {
        Assert.Equal(expected, StatisticsBridgeContract.SameSampleWindow(current, previous, frequency));
    }

    [Fact]
    public void Statistics_options_and_actions_are_allowlisted()
    {
        Assert.Equal(new[]
        {
            "SPPerHour", "ItemsPerHour", "KillsPerHour", "GoldPerHour", "EXPPerHour",
            "SPGained", "ItemsPicked", "LevelUps", "Kills", "GoldGained", "EXPGained",
            "Deaths", "BottingTime"
        }, StatisticsBridgeContract.OptionNames);
        Assert.Equal(new[] { "refresh", "resetAll", "resetStatistic" }, StatisticsBridgeContract.ActionNames);
        Assert.True(StatisticsBridgeContract.IsOption("BottingTime"));
        Assert.False(StatisticsBridgeContract.IsOption("persistTotals"));
        Assert.True(StatisticsBridgeContract.IsAction("resetAll"));
        Assert.False(StatisticsBridgeContract.IsAction("resetProfile"));
    }

    [Theory]
    [InlineData("BottingTime")]
    [InlineData("EXPPerHour")]
    [InlineData("Custom_Statistic2")]
    public void Statistic_names_accept_identifier_characters(string name)
    {
        Assert.True(StatisticsBridgeContract.IsValidStatisticName(name));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("Botting Time")]
    [InlineData("BottingTime|All")]
    [InlineData("BottingTime\n")]
    [InlineData(" statistic")]
    public void Malformed_statistic_names_are_rejected(string name)
    {
        Assert.False(StatisticsBridgeContract.IsValidStatisticName(name));
    }

    [Fact]
    public void Overlong_statistic_names_are_rejected()
    {
        Assert.False(StatisticsBridgeContract.IsValidStatisticName(new string('a', 65)));
    }

    [Fact]
    public void Statistics_contract_contains_runtime_and_profile_fields()
    {
        Assert.NotNull(typeof(StatisticsSettings).GetProperty(nameof(StatisticsSettings.profileLoaded)));
        Assert.NotNull(typeof(StatisticsSettings).GetProperty(nameof(StatisticsSettings.playerReady)));
        Assert.NotNull(typeof(StatisticsSettings).GetProperty(nameof(StatisticsSettings.sessionId)));
        Assert.NotNull(typeof(StatisticsSettings).GetProperty(nameof(StatisticsSettings.sessionStartedAt)));
        Assert.NotNull(typeof(StatisticsSettings).GetProperty(nameof(StatisticsSettings.statistics)));
        Assert.NotNull(typeof(StatisticInfo).GetProperty(nameof(StatisticInfo.value)));
        Assert.NotNull(typeof(StatisticInfo).GetProperty(nameof(StatisticInfo.active)));
        Assert.NotNull(typeof(BridgeResponse).GetProperty(nameof(BridgeResponse.statistics)));
    }
}
