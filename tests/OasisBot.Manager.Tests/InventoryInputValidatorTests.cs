using OasisBot.Manager.Services;
using Xunit;

namespace OasisBot.Manager.Tests;

public class InventoryInputValidatorTests
{
    [Fact]
    public void Parse_code_name_list_trims_and_skips_blank_lines()
    {
        var result = InventoryInputValidator.ParseCodeNameList(" HP_POTION_01\r\n\r\nMP_POTION_01  \n");
        Assert.Equal(new[] { "HP_POTION_01", "MP_POTION_01" }, result);
        Assert.Empty(InventoryInputValidator.ParseCodeNameList(null));
        Assert.Empty(InventoryInputValidator.ParseCodeNameList(" \r\n\t"));
    }

    [Fact]
    public void Parse_code_name_list_rejects_duplicates()
    {
        Assert.Throws<ArgumentException>(() => InventoryInputValidator.ParseCodeNameList("ITEM_A\nITEM_A"));
    }

    [Theory]
    [InlineData("ITEM A")]
    [InlineData("ITEM\tA")]
    public void Parse_code_name_list_rejects_whitespace_inside_names(string value)
    {
        Assert.Throws<ArgumentException>(() => InventoryInputValidator.ParseCodeNameList(value));
    }

    [Fact]
    public void Parse_code_name_list_treats_line_breaks_as_item_separators()
    {
        Assert.Equal(new[] { "ITEM", "A" }, InventoryInputValidator.ParseCodeNameList("ITEM\nA"));
    }

    [Fact]
    public void Parse_code_name_list_preserves_original_case()
    {
        var result = InventoryInputValidator.ParseCodeNameList("item_a\nITEM_A");
        Assert.Equal(new[] { "item_a", "ITEM_A" }, result);
    }

    [Theory]
    [InlineData(-1, false)]
    [InlineData(0, true)]
    [InlineData(9, true)]
    [InlineData(10, false)]
    public void Container_validation_matches_bridge(int index, bool expected)
    {
        Assert.Equal(expected, InventoryInputValidator.IsValidContainer(index));
    }

    [Theory]
    [InlineData("ITEM_A", true)]
    [InlineData("item.a-1_2", true)]
    [InlineData("", false)]
    [InlineData("ITEM A", false)]
    [InlineData("ITEM\nA", false)]
    public void Code_name_validation_is_shared(string value, bool expected)
    {
        Assert.Equal(expected, InventoryInputValidator.IsValidCodeName(value));
    }
}
