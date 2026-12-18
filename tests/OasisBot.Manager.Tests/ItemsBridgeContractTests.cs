using RSBot.Core.Bridge;
using Xunit;

namespace OasisBot.Manager.Tests;

public class ItemsBridgeContractTests
{
    [Fact]
    public void Items_option_list_and_action_names_are_allowlisted()
    {
        Assert.Equal(15, ItemsBridgeContract.OptionNames.Length);
        Assert.True(ItemsBridgeContract.OptionNames.All(name => !string.IsNullOrWhiteSpace(name)));
        Assert.Equal(new[] { "sell", "store", "pickup" }, ItemsBridgeContract.ListNames);
        Assert.Contains("clearSearch", ItemsBridgeContract.ActionNames);
        Assert.DoesNotContain("saveProfile", ItemsBridgeContract.ActionNames);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    public void Store_categories_are_bounded(int category)
    {
        Assert.True(ItemsBridgeContract.IsValidStore(category));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(5)]
    [InlineData(100)]
    public void Invalid_store_categories_are_rejected(int category)
    {
        Assert.False(ItemsBridgeContract.IsValidStore(category));
    }

    [Theory]
    [InlineData("ITEM001")]
    [InlineData("EVENT_GIFT")]
    [InlineData("ETC_ARROW")]
    public void Valid_code_names_are_accepted(string value)
    {
        Assert.True(ItemsBridgeContract.IsValidCodeName(value));
        Assert.Null(ItemsBridgeContract.ValidateList("sell", new[] { value }));
        Assert.Null(ItemsBridgeContract.ValidateList("pickup", new[] { value + "|True", "ITEM2|False" }));
    }

    [Theory]
    [InlineData("")]
    [InlineData("BAD NAME")]
    [InlineData("BAD\tNAME")]
    [InlineData("BAD\nNAME")]
    [InlineData("ITEM|False|extra")]
    public void Invalid_code_names_are_rejected(string value)
    {
        Assert.False(ItemsBridgeContract.IsValidCodeName(value));
    }

    [Fact]
    public void Pickup_entries_require_explicit_boolean_mode()
    {
        Assert.NotNull(ItemsBridgeContract.ValidateList("pickup", new[] { "ITEM" }));
        Assert.NotNull(ItemsBridgeContract.ValidateList("pickup", new[] { "ITEM|yes" }));
        Assert.Null(ItemsBridgeContract.ValidateList("pickup", new[] { "ITEM|true", "ITEM2|False" }));
    }

    [Fact]
    public void Unknown_lists_and_large_lists_are_rejected()
    {
        Assert.NotNull(ItemsBridgeContract.ValidateList("unknown", Array.Empty<string>()));
        var values = Enumerable.Range(0, 4097).Select(index => "ITEM" + index).ToArray();
        Assert.NotNull(ItemsBridgeContract.ValidateList("sell", values));
    }

    [Fact]
    public void Shopping_entries_accept_valid_bounds_and_reject_duplicates()
    {
        var first = new ItemShoppingEntryInfo { category = 0, packageCodeName = "PKG_POTION_01", amount = 1 };
        var last = new ItemShoppingEntryInfo { category = 4, packageCodeName = "PKG_RING", amount = 1_000_000 };
        Assert.Null(ItemsBridgeContract.ValidateShopping(new[] { first, last }));
        Assert.NotNull(ItemsBridgeContract.ValidateShopping(new[] { first, first }));
        Assert.NotNull(ItemsBridgeContract.ValidateShopping(new[] { new ItemShoppingEntryInfo { category = 5, packageCodeName = "PKG", amount = 1 } }));
        Assert.NotNull(ItemsBridgeContract.ValidateShopping(new[] { new ItemShoppingEntryInfo { category = 0, packageCodeName = "PKG", amount = 0 } }));
    }

    [Fact]
    public void Filter_degree_and_search_limits_are_enforced()
    {
        Assert.Null(ItemsBridgeContract.ValidateFilter(new ItemsFilter { degreeFrom = 0, degreeTo = 100, search = new string('A', 128) }));
        Assert.NotNull(ItemsBridgeContract.ValidateFilter(new ItemsFilter { degreeFrom = -1 }));
        Assert.NotNull(ItemsBridgeContract.ValidateFilter(new ItemsFilter { degreeFrom = 5, degreeTo = 4 }));
        Assert.NotNull(ItemsBridgeContract.ValidateFilter(new ItemsFilter { search = new string('A', 129) }));
        Assert.NotNull(ItemsBridgeContract.ValidateFilter(new ItemsFilter { search = "bad\nname" }));
        Assert.NotNull(ItemsBridgeContract.ValidateFilter(null));
    }
}
