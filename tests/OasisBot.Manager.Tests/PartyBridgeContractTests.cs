using RSBot.Core.Bridge;
using Xunit;

namespace OasisBot.Manager.Tests;

public class PartyBridgeContractTests
{
    [Fact]
    public void Party_options_cover_the_original_configuration()
    {
        Assert.Equal(18, PartyBridgeContract.OptionNames.Length);
        Assert.Equal(PartyBridgeContract.OptionNames.Length, PartyBridgeContract.OptionNames.Distinct().Count());
        foreach (var name in PartyBridgeContract.OptionNames)
            Assert.NotNull(typeof(PartySettings).GetProperty(name));
    }

    [Fact]
    public void Party_lists_cover_original_lists()
    {
        Assert.Equal(new[] { "autoPartyList", "commandAllowedPlayers", "buffGroups" }, PartyBridgeContract.ListNames);
        foreach (var name in PartyBridgeContract.ListNames)
            Assert.NotNull(typeof(PartySettings).GetProperty(name));
    }

    [Fact]
    public void Party_text_settings_cover_original_fields()
    {
        Assert.Equal(5, PartyBridgeContract.TextNames.Length);
        Assert.Equal(PartyBridgeContract.TextNames.Length, PartyBridgeContract.TextNames.Distinct().Count());
        foreach (var name in PartyBridgeContract.TextNames)
            Assert.NotNull(typeof(PartySettings).GetProperty(name));
    }

    [Theory]
    [InlineData("levelFrom", 1, 140)]
    [InlineData("levelTo", 1, 140)]
    [InlineData("purpose", 0, 3)]
    public void Party_number_boundaries_match_the_contract(string name, int minimum, int maximum)
    {
        Assert.True(PartyBridgeContract.TryGetNumberRule(name, out var rule));
        Assert.NotNull(rule);
        Assert.Equal(minimum, rule.Minimum);
        Assert.Equal(maximum, rule.Maximum);
        Assert.Null(PartyBridgeContract.ValidateNumber(name, minimum));
        Assert.Null(PartyBridgeContract.ValidateNumber(name, maximum));
        Assert.NotNull(PartyBridgeContract.ValidateNumber(name, minimum - 1));
        Assert.NotNull(PartyBridgeContract.ValidateNumber(name, maximum + 1));
    }

    [Fact]
    public void Party_number_validation_rejects_fractions_and_unknown_names()
    {
        Assert.Equal("Enter a whole number.", PartyBridgeContract.ValidateNumber("levelFrom", 1.5m));
        Assert.Equal("Unknown Party number: missing", PartyBridgeContract.ValidateNumber("missing", 1));
    }

    [Theory]
    [InlineData(1, 140, null)]
    [InlineData(140, 140, null)]
    [InlineData(0, 140, "Party levels must be between 1 and 140.")]
    [InlineData(1, 141, "Party levels must be between 1 and 140.")]
    [InlineData(141, 1, "Party levels must be between 1 and 140.")]
    [InlineData(100, 99, "Minimum level cannot be greater than maximum level.")]
    public void Party_level_pairs_are_validated(int from, int to, string? expected)
    {
        Assert.Equal(expected, PartyBridgeContract.ValidateLevels(from, to));
    }

    [Fact]
    public void Party_lists_reject_duplicates_missing_default_and_malformed_names()
    {
        Assert.Null(PartyBridgeContract.ValidateList("autoPartyList", new[] { "Alice", "Bob" }));
        Assert.NotNull(PartyBridgeContract.ValidateList("autoPartyList", new[] { "Alice", "alice" }));
        Assert.NotNull(PartyBridgeContract.ValidateList("autoPartyList", new[] { "" }));
        Assert.NotNull(PartyBridgeContract.ValidateList("autoPartyList", new[] { "Alice\nBob" }));
        Assert.NotNull(PartyBridgeContract.ValidateList("buffGroups", new[] { "Party" }));
        Assert.Null(PartyBridgeContract.ValidateList("buffGroups", new[] { "Default", "Hunting" }));
        Assert.NotNull(PartyBridgeContract.ValidateList("buffGroups", new[] { "Default", "Bad:Group" }));
        Assert.NotNull(PartyBridgeContract.ValidateList("buffGroups", new[] { "Default", "Bad;Group" }));
    }

    [Fact]
    public void Party_lists_reject_null_unknown_and_oversized_values()
    {
        Assert.Equal("Party list cannot be null.", PartyBridgeContract.ValidateList("autoPartyList", null));
        Assert.Equal("Unknown Party list: missing", PartyBridgeContract.ValidateList("missing", Array.Empty<string>()));
        Assert.NotNull(PartyBridgeContract.ValidateList("autoPartyList", Enumerable.Range(0, 257).Select(index => "Player" + index).ToArray()));
    }

    [Theory]
    [InlineData("matchingTitle", "Hunting party", null)]
    [InlineData("matchingTitle", "", null)]
    [InlineData("selectedBuffGroup", "Default", null)]
    [InlineData("selectedBuffGroup", "", "Buffing group names cannot be empty or contain ':' or ';'.")]
    [InlineData("selectedBuffGroup", "Bad:Group", "Buffing group names cannot be empty or contain ':' or ';'.")]
    [InlineData("masterCharacterName", "Alice\nBob", "masterCharacterName cannot contain control characters.")]
    [InlineData("missing", "value", "Unknown Party text setting: missing")]
    public void Party_text_validation_matches_original_storage(string name, string value, string? expected)
    {
        Assert.Equal(expected, PartyBridgeContract.ValidateText(name, value));
    }

    [Fact]
    public void Party_commands_and_response_are_defined()
    {
        Assert.Equal("getParty", BridgeCommands.GetParty);
        Assert.Equal("setParty", BridgeCommands.SetParty);
        Assert.Equal("setPartyNumber", BridgeCommands.SetPartyNumber);
        Assert.Equal("setPartyText", BridgeCommands.SetPartyText);
        Assert.Equal("setPartyList", BridgeCommands.SetPartyList);
        Assert.Equal("setPartyBuff", BridgeCommands.SetPartyBuff);
        Assert.Equal("partyAction", BridgeCommands.PartyAction);
        Assert.NotNull(typeof(BridgeResponse).GetProperty(nameof(BridgeResponse.party)));
        Assert.NotNull(typeof(BridgeRequest).GetProperty(nameof(BridgeRequest.names)));
    }

    [Fact]
    public void Party_state_contains_live_roster_matching_and_buffing_data()
    {
        Assert.NotNull(typeof(PartySettings).GetProperty(nameof(PartySettings.members)));
        Assert.NotNull(typeof(PartySettings).GetProperty(nameof(PartySettings.matchingEntries)));
        Assert.NotNull(typeof(PartySettings).GetProperty(nameof(PartySettings.buffMembers)));
        Assert.NotNull(typeof(PartySettings).GetProperty(nameof(PartySettings.buffSkills)));
        Assert.NotNull(typeof(PartySettings).GetProperty(nameof(PartySettings.matchingBusy)));
    }
}
