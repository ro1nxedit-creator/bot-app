using RSBot.Core.Bridge;
using Xunit;

namespace OasisBot.Manager.Tests;

public class BridgeContractTests
{
    [Fact]
    public void Protocol_version_is_v12()
    {
        Assert.Equal(12, BridgeProtocol.CurrentVersion);
    }

    [Theory]
    [InlineData(nameof(GeneralSettings.silkroadPath))]
    [InlineData(nameof(GeneralSettings.clientType))]
    [InlineData(nameof(GeneralSettings.clientRunning))]
    [InlineData(nameof(GeneralSettings.clientless))]
    [InlineData(nameof(GeneralSettings.clientVisible))]
    [InlineData(nameof(GeneralSettings.pending))]
    [InlineData(nameof(GeneralSettings.pathValid))]
    [InlineData(nameof(GeneralSettings.lastActionError))]
    public void General_contract_contains_state_fields(string propertyName)
    {
        Assert.NotNull(typeof(GeneralSettings).GetProperty(propertyName));
    }

    [Fact]
    public void Status_contract_contains_protocol_version()
    {
        Assert.NotNull(typeof(BridgeStatus).GetProperty(nameof(BridgeStatus.protocolVersion)));
    }

    [Fact]
    public void Log_response_and_runtime_fields_are_in_the_contract()
    {
        Assert.NotNull(typeof(BridgeResponse).GetProperty(nameof(BridgeResponse.log)));
        Assert.NotNull(typeof(LogSettings).GetProperty(nameof(LogSettings.entries)));
        Assert.NotNull(typeof(LogSettings).GetProperty(nameof(LogSettings.logDirectory)));
        Assert.NotNull(typeof(LogEntryInfo).GetProperty(nameof(LogEntryInfo.sequence)));
    }

    [Theory]
    [InlineData(nameof(BridgeRequest.x))]
    [InlineData(nameof(BridgeRequest.y))]
    [InlineData(nameof(BridgeRequest.region))]
    [InlineData(nameof(BridgeRequest.radius))]
    [InlineData(nameof(BridgeRequest.areaIndex))]
    [InlineData(nameof(BridgeRequest.rarityIndex))]
    [InlineData(nameof(BridgeRequest.skillIds))]
    [InlineData(nameof(BridgeRequest.iconKeys))]
    [InlineData(nameof(BridgeRequest.memberId))]
    [InlineData(nameof(BridgeRequest.names))]
    [InlineData(nameof(BridgeRequest.slot))]
    [InlineData(nameof(BridgeRequest.mapId))]
    [InlineData(nameof(BridgeRequest.itemsFilter))]
    [InlineData(nameof(BridgeRequest.itemsShopping))]
    [InlineData(nameof(BridgeRequest.value))]
    [InlineData(nameof(BridgeRequest.number))]
    [InlineData(nameof(BridgeRequest.receiver))]
    public void Bridge_request_fields_are_in_the_contract(string propertyName)
    {
        Assert.NotNull(typeof(BridgeRequest).GetProperty(propertyName));
    }
}
