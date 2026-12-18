using RSBot.Core.Bridge;
using Xunit;

namespace OasisBot.Manager.Tests;

public class BridgeContractTests
{
    [Fact]
    public void Protocol_version_is_v3()
    {
        Assert.Equal(3, BridgeProtocol.CurrentVersion);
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

    [Theory]
    [InlineData(nameof(BridgeRequest.x))]
    [InlineData(nameof(BridgeRequest.y))]
    [InlineData(nameof(BridgeRequest.region))]
    [InlineData(nameof(BridgeRequest.radius))]
    [InlineData(nameof(BridgeRequest.areaIndex))]
    public void Training_area_request_fields_are_in_the_contract(string propertyName)
    {
        Assert.NotNull(typeof(BridgeRequest).GetProperty(propertyName));
    }
}
