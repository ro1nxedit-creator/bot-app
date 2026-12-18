using OasisBot.Manager.Services;
using Xunit;

namespace OasisBot.Manager.Tests;

public class ItemsInputValidatorTests
{
    [Fact]
    public void Code_name_lists_trim_blank_lines_and_reject_whitespace_inside_names()
    {
        Assert.Equal(new[] { "ITEM1", "ITEM2" }, ItemsInputValidator.ParseCodeNameList(" ITEM1 \r\n\r\nITEM2\n"));
        Assert.Throws<ArgumentException>(() => ItemsInputValidator.ParseCodeNameList("BAD NAME"));
    }

    [Fact]
    public void Pickup_list_parser_preserves_character_only_flag()
    {
        Assert.Equal(new[] { "ITEM1|True", "ITEM2|False" }, ItemsInputValidator.ParsePickupList("ITEM1|True\nITEM2|False"));
        Assert.Throws<ArgumentException>(() => ItemsInputValidator.ParsePickupList("ITEM1|maybe"));
    }

    [Fact]
    public void Pickup_list_formatter_uses_original_serialization()
    {
        var text = ItemsInputValidator.FormatPickupList(new[] { ("ITEM1", true), ("ITEM2", false) });
        Assert.Equal("ITEM1|True" + Environment.NewLine + "ITEM2|False", text);
    }

    [Theory]
    [InlineData("1", 1)]
    [InlineData("250", 250)]
    [InlineData("1000000", 1_000_000)]
    public void Shopping_amounts_accept_whole_numbers(string text, int expected)
    {
        Assert.Equal(expected, ItemsInputValidator.ParseAmount(text));
    }

    [Theory]
    [InlineData("0")]
    [InlineData("-1")]
    [InlineData("1.5")]
    [InlineData("1000001")]
    [InlineData("")]
    public void Shopping_amounts_reject_invalid_values(string text)
    {
        Assert.Throws<ArgumentException>(() => ItemsInputValidator.ParseAmount(text));
    }
}
