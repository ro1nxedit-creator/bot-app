using RSBot.Core.Bridge;
using Xunit;

namespace OasisBot.Manager.Tests;

public class InventoryBridgeContractTests
{
    [Fact]
    public void Item_fingerprint_changes_when_selection_details_change()
    {
        var original = InventoryBridgeContract.ItemFingerprint(123, 5, 2, 100);
        Assert.Equal("123:5:2:100", original);
        Assert.NotEqual(original, InventoryBridgeContract.ItemFingerprint(124, 5, 2, 100));
        Assert.NotEqual(original, InventoryBridgeContract.ItemFingerprint(123, 4, 2, 100));
        Assert.NotEqual(original, InventoryBridgeContract.ItemFingerprint(123, 5, 3, 100));
        Assert.NotEqual(original, InventoryBridgeContract.ItemFingerprint(123, 5, 2, 99));
    }

    [Fact]
    public void Inventory_commands_are_registered()
    {
        Assert.Equal("getInventory", BridgeCommands.GetInventory);
        Assert.Equal("setInventory", BridgeCommands.SetInventory);
        Assert.Equal("setInventoryList", BridgeCommands.SetInventoryList);
        Assert.Equal("inventoryAction", BridgeCommands.InventoryAction);
    }

    [Theory]
    [InlineData(nameof(InventorySettings.containerIndex))]
    [InlineData(nameof(InventorySettings.containers))]
    [InlineData(nameof(InventorySettings.items))]
    [InlineData(nameof(InventorySettings.itemsAtTrainplace))]
    [InlineData(nameof(InventorySettings.autoUseAccordingToPurpose))]
    [InlineData(nameof(InventorySettings.optionalTeleports))]
    [InlineData(nameof(InventorySettings.autoSort))]
    public void Inventory_state_contract_contains_fields(string propertyName)
    {
        Assert.NotNull(typeof(InventorySettings).GetProperty(propertyName));
    }

    [Theory]
    [InlineData(nameof(InventoryItemInfo.slot))]
    [InlineData(nameof(InventoryItemInfo.itemId))]
    [InlineData(nameof(InventoryItemInfo.codeName))]
    [InlineData(nameof(InventoryItemInfo.name))]
    [InlineData(nameof(InventoryItemInfo.amount))]
    [InlineData(nameof(InventoryItemInfo.iconKey))]
    [InlineData(nameof(InventoryItemInfo.useAtTrainingPlace))]
    [InlineData(nameof(InventoryItemInfo.autoUseAccordingToPurpose))]
    [InlineData(nameof(InventoryItemInfo.isReverseScroll))]
    public void Inventory_item_contract_contains_fields(string propertyName)
    {
        Assert.NotNull(typeof(InventoryItemInfo).GetProperty(propertyName));
    }

    [Fact]
    public void Response_and_request_support_inventory_payloads()
    {
        Assert.NotNull(typeof(BridgeResponse).GetProperty(nameof(BridgeResponse.inventory)));
        Assert.NotNull(typeof(BridgeRequest).GetProperty(nameof(BridgeRequest.slot)));
        Assert.NotNull(typeof(BridgeRequest).GetProperty(nameof(BridgeRequest.mapId)));
    }

    [Theory]
    [InlineData("autoSort", true)]
    [InlineData("itemsAtTrainplace", true)]
    [InlineData("autoUseAccordingToPurpose", true)]
    [InlineData("unknown", false)]
    public void Inventory_option_and_list_names_are_checked(string name, bool expected)
    {
        Assert.Equal(expected, InventoryBridgeContract.IsOption(name) || InventoryBridgeContract.IsList(name));
    }

    [Theory]
    [InlineData("use", true)]
    [InlineData("drop", true)]
    [InlineData("moveToPet", true)]
    [InlineData("moveToPlayer", true)]
    [InlineData("useRecall", true)]
    [InlineData("useDeath", true)]
    [InlineData("useMap", true)]
    [InlineData("toggleTrainingItem", true)]
    [InlineData("togglePurposeItem", true)]
    [InlineData("sort", true)]
    [InlineData("deleteAll", false)]
    public void Inventory_actions_are_allowlisted(string name, bool expected)
    {
        Assert.Equal(expected, InventoryBridgeContract.IsAction(name));
    }

    [Theory]
    [InlineData(-1, false)]
    [InlineData(0, true)]
    [InlineData(9, true)]
    [InlineData(10, false)]
    public void Container_indexes_match_the_original_tabs(int index, bool expected)
    {
        Assert.Equal(expected, InventoryBridgeContract.IsValidContainer(index));
    }

    [Theory]
    [InlineData("itemsAtTrainplace")]
    [InlineData("autoUseAccordingToPurpose")]
    public void Valid_code_name_lists_are_accepted(string name)
    {
        Assert.Null(InventoryBridgeContract.ValidateList(name, new[] { "HP_POTION_01", "MP_POTION_01" }));
        Assert.Null(InventoryBridgeContract.ValidateList(name, Array.Empty<string>()));
    }

    [Theory]
    [InlineData("unknown")]
    [InlineData("")]
    public void Unknown_or_empty_list_names_are_rejected(string name)
    {
        Assert.NotNull(InventoryBridgeContract.ValidateList(name, Array.Empty<string>()));
    }

    [Fact]
    public void Null_lists_and_duplicate_code_names_are_rejected()
    {
        Assert.NotNull(InventoryBridgeContract.ValidateList("itemsAtTrainplace", null));
        Assert.NotNull(InventoryBridgeContract.ValidateList("itemsAtTrainplace", new[] { "ITEM_A", "ITEM_A" }));
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("ITEM A")]
    [InlineData("ITEM\nA")]
    public void Empty_whitespace_and_control_code_names_are_rejected(string value)
    {
        Assert.NotNull(InventoryBridgeContract.ValidateList("itemsAtTrainplace", new[] { value }));
    }

    [Fact]
    public void Code_name_length_and_list_size_boundaries_are_enforced()
    {
        Assert.Null(InventoryBridgeContract.ValidateList("itemsAtTrainplace", new[] { new string('A', 64) }));
        Assert.NotNull(InventoryBridgeContract.ValidateList("itemsAtTrainplace", new[] { new string('A', 65) }));
        Assert.Null(InventoryBridgeContract.ValidateList("itemsAtTrainplace", Enumerable.Range(0, 512).Select(i => "ITEM_" + i).ToArray()));
        Assert.NotNull(InventoryBridgeContract.ValidateList("itemsAtTrainplace", Enumerable.Range(0, 513).Select(i => "ITEM_" + i).ToArray()));
    }
}
