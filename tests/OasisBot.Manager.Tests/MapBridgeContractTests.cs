using RSBot.Core.Bridge;
using Xunit;

namespace OasisBot.Manager.Tests;

public class MapBridgeContractTests
{
    [Fact]
    public void Map_frame_age_must_be_recent_and_nonnegative()
    {
        Assert.True(MapBridgeContract.IsFrameAgeValid(TimeSpan.Zero));
        Assert.True(MapBridgeContract.IsFrameAgeValid(TimeSpan.FromSeconds(30)));
        Assert.False(MapBridgeContract.IsFrameAgeValid(TimeSpan.FromSeconds(31)));
        Assert.False(MapBridgeContract.IsFrameAgeValid(TimeSpan.FromSeconds(-1)));
    }

    [Fact]
    public void Map_options_and_actions_are_allowlisted()
    {
        Assert.Equal(new[] { "collisionDetection", "autoSelectUnique" }, MapBridgeContract.OptionNames);
        Assert.Equal(new[] { "refresh", "moveTo", "resetNavMesh" }, MapBridgeContract.ActionNames);
        Assert.Equal(new[] { "Monsters", "Players", "Party", "NPCs", "COS", "Portals", "All" }, MapBridgeContract.ViewTypeNames);
        Assert.True(MapBridgeContract.IsOption("collisionDetection"));
        Assert.True(MapBridgeContract.IsOption("autoSelectUnique"));
        Assert.False(MapBridgeContract.IsOption("saveProfile"));
        Assert.False(MapBridgeContract.IsAction("teleportAnywhere"));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    [InlineData(6)]
    public void Original_map_view_types_are_valid(int viewType)
    {
        Assert.True(MapBridgeContract.IsValidViewType(viewType));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(7)]
    [InlineData(100)]
    public void Invalid_map_view_types_are_rejected(int viewType)
    {
        Assert.False(MapBridgeContract.IsValidViewType(viewType));
    }

    [Theory]
    [InlineData(0.0, 0.0)]
    [InlineData(0.5, 0.5)]
    [InlineData(1.0, 1.0)]
    public void Normalized_map_points_are_valid(double x, double y)
    {
        Assert.True(MapBridgeContract.IsValidMapPoint(x, y));
    }

    [Theory]
    [InlineData(-0.01, 0.5)]
    [InlineData(1.01, 0.5)]
    [InlineData(0.5, -0.01)]
    [InlineData(0.5, 1.01)]
    public void Out_of_range_map_points_are_rejected(double x, double y)
    {
        Assert.False(MapBridgeContract.IsValidMapPoint(x, y));
    }

    [Fact]
    public void Non_finite_map_points_are_rejected()
    {
        Assert.False(MapBridgeContract.IsValidMapPoint(double.NaN, 0.5));
        Assert.False(MapBridgeContract.IsValidMapPoint(0.5, double.PositiveInfinity));
        Assert.False(MapBridgeContract.IsValidMapPoint(double.NegativeInfinity, 0.5));
    }

    [Fact]
    public void Map_contract_contains_live_state_fields()
    {
        Assert.NotNull(typeof(MapSettings).GetProperty(nameof(MapSettings.entities)));
        Assert.NotNull(typeof(MapSettings).GetProperty(nameof(MapSettings.regionName)));
        Assert.NotNull(typeof(MapSettings).GetProperty(nameof(MapSettings.navMeshReady)));
        Assert.NotNull(typeof(MapEntityInfo).GetProperty(nameof(MapEntityInfo.uniqueId)));
        Assert.NotNull(typeof(MapEntityInfo).GetProperty(nameof(MapEntityInfo.distance)));
        Assert.NotNull(typeof(BridgeResponse).GetProperty(nameof(BridgeResponse.map)));
        Assert.NotNull(typeof(BridgeResponse).GetProperty(nameof(BridgeResponse.mapImage)));
    }
}
