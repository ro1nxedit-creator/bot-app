using System;
using RSBot.Core.Bridge;
using Xunit;

namespace OasisBot.Manager.Tests;

public class LogBridgeContractTests
{
    [Theory]
    [InlineData("enabled")]
    [InlineData("normal")]
    [InlineData("debug")]
    [InlineData("warning")]
    [InlineData("error")]
    public void Original_options_are_supported(string option)
    {
        Assert.True(LogBridgeContract.IsOption(option));
        Assert.True(LogBridgeContract.IsOption(option.ToUpperInvariant()));
    }

    [Theory]
    [InlineData("")]
    [InlineData("fatal")]
    [InlineData("timestamp")]
    [InlineData("clearAll")]
    public void Unknown_options_are_rejected(string option)
    {
        Assert.False(LogBridgeContract.IsOption(option));
    }

    [Theory]
    [InlineData("refresh", true)]
    [InlineData("clear", true)]
    [InlineData("CLEAR", true)]
    [InlineData("clearAll", false)]
    [InlineData("", false)]
    public void Actions_match_original_log(string action, bool expected)
    {
        Assert.Equal(expected, LogBridgeContract.IsAction(action));
    }

    [Theory]
    [InlineData("Notify", "normal")]
    [InlineData("normal", "normal")]
    [InlineData("Debug", "debug")]
    [InlineData("Warning", "warning")]
    [InlineData("Error", "error")]
    [InlineData("Fatal", "error")]
    public void Levels_map_to_original_display_filters(string level, string expected)
    {
        Assert.Equal(expected, LogBridgeContract.NormalizeLevel(level));
        Assert.True(LogBridgeContract.IsLevel(expected));
    }

    [Theory]
    [InlineData("message")]
    [InlineData("first line\nsecond line")]
    [InlineData("tab\tmessage")]
    public void Diagnostic_text_is_valid(string message)
    {
        Assert.True(LogBridgeContract.IsValidMessage(message));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("bad\0message")]
    public void Empty_or_control_text_is_rejected(string message)
    {
        Assert.False(LogBridgeContract.IsValidMessage(message));
    }

    [Fact]
    public void Refresh_never_clears_history()
    {
        Assert.False(LogBridgeContract.ShouldClearHistory("refresh"));
        Assert.True(LogBridgeContract.ShouldClearHistory("clear"));
        Assert.True(LogBridgeContract.ShouldClearHistory("CLEAR"));
        Assert.False(LogBridgeContract.ShouldClearHistory(null));
    }

    [Fact]
    public void History_is_bounded_and_snapshot_is_smaller_than_retention()
    {
        Assert.Equal(1000, LogBridgeContract.MaxRetainedEntries);
        Assert.Equal(300, LogBridgeContract.SnapshotEntryCount);
        Assert.True(LogBridgeContract.SnapshotEntryCount < LogBridgeContract.MaxRetainedEntries);
        Assert.False(LogBridgeContract.IsValidMessage(new string('x', LogBridgeContract.MaxMessageLength + 1)));
    }

    [Fact]
    public void Dto_contract_has_runtime_and_filter_fields()
    {
        Assert.Equal(5, LogBridgeContract.OptionNames.Length);
        Assert.Equal(4, LogBridgeContract.LevelNames.Length);
        Assert.Equal(2, LogBridgeContract.Actions.Length);
        Assert.Equal(typeof(LogEntryInfo), typeof(LogSettings).GetProperty(nameof(LogSettings.entries)).PropertyType.GetElementType());
        Assert.Equal(typeof(long), typeof(LogEntryInfo).GetProperty(nameof(LogEntryInfo.sequence)).PropertyType);
        Assert.Equal(typeof(bool), typeof(LogSettings).GetProperty(nameof(LogSettings.enabled)).PropertyType);
        Assert.Equal(typeof(bool), typeof(LogSettings).GetProperty(nameof(LogSettings.truncated)).PropertyType);
    }
}
