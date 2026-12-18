using RSBot.Core.Bridge;
using Xunit;

namespace OasisBot.Manager.Tests;

public class ChatBridgeContractTests
{
    [Fact]
    public void Chat_channels_and_actions_are_allowlisted()
    {
        Assert.Equal(new[]
        {
            "all", "private", "party", "guild", "union", "academy", "global", "stall", "unique"
        }, ChatBridgeContract.ChannelNames);
        Assert.Equal(new[]
        {
            "all", "private", "party", "guild", "union", "academy", "global"
        }, ChatBridgeContract.SendableChannelNames);
        Assert.Equal(new[] { "refresh", "clear", "clearAll" }, ChatBridgeContract.ActionNames);
        Assert.True(ChatBridgeContract.IsChannel("private"));
        Assert.False(ChatBridgeContract.IsChannel("notice"));
        Assert.True(ChatBridgeContract.CanSend("global"));
        Assert.False(ChatBridgeContract.CanSend("stall"));
        Assert.False(ChatBridgeContract.CanSend("unique"));
        Assert.True(ChatBridgeContract.IsAction("clearAll"));
        Assert.False(ChatBridgeContract.IsAction("deleteHistory"));
    }

    [Theory]
    [InlineData("all", 1)]
    [InlineData("private", 2)]
    [InlineData("party", 4)]
    [InlineData("guild", 5)]
    [InlineData("global", 6)]
    [InlineData("union", 11)]
    [InlineData("academy", 16)]
    [InlineData("stall", 0)]
    [InlineData("unique", 0)]
    public void Sendable_channels_map_to_original_chat_types(string channel, int expected)
    {
        Assert.Equal(expected, ChatBridgeContract.GetChatTypeValue(channel));
    }

    [Fact]
    public void Chat_messages_accept_single_line_text_within_the_safe_limit()
    {
        Assert.True(ChatBridgeContract.IsValidMessage("Hello world"));
        Assert.True(ChatBridgeContract.IsValidMessage(new string('a', ChatBridgeContract.MaxMessageLength)));
        Assert.False(ChatBridgeContract.IsValidMessage(new string('a', ChatBridgeContract.MaxMessageLength + 1)));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("line one\nline two")]
    [InlineData("line one\rline two")]
    [InlineData("control\u0001character")]
    public void Empty_multiline_or_control_character_messages_are_rejected(string message)
    {
        Assert.False(ChatBridgeContract.IsValidMessage(message));
    }

    [Fact]
    public void Private_recipients_are_required_and_bounded()
    {
        Assert.False(ChatBridgeContract.IsValidReceiver(null, true));
        Assert.False(ChatBridgeContract.IsValidReceiver("", true));
        Assert.False(ChatBridgeContract.IsValidReceiver("   ", true));
        Assert.True(ChatBridgeContract.IsValidReceiver("Player", true));
        Assert.True(ChatBridgeContract.IsValidReceiver(new string('a', ChatBridgeContract.MaxReceiverLength), true));
        Assert.False(ChatBridgeContract.IsValidReceiver(new string('a', ChatBridgeContract.MaxReceiverLength + 1), true));
        Assert.False(ChatBridgeContract.IsValidReceiver("Player\n", true));
        Assert.False(ChatBridgeContract.IsValidReceiver("Two Players", true));
        Assert.True(ChatBridgeContract.IsValidReceiver(null, false));
    }

    [Fact]
    public void History_text_is_bounded_and_marks_truncation()
    {
        var longText = new string('a', ChatBridgeContract.MaxStoredMessageLength + 1);
        var result = ChatBridgeContract.LimitHistoryText(longText, ChatBridgeContract.MaxStoredMessageLength);
        Assert.Equal(ChatBridgeContract.MaxStoredMessageLength, result.Length);
        Assert.EndsWith("…", result);
        Assert.Equal("short", ChatBridgeContract.LimitHistoryText("short", 10));
    }

    [Fact]
    public void Chat_contract_contains_history_and_profile_fields()
    {
        Assert.Equal(500, ChatBridgeContract.MaxMessagesPerChannel);
        Assert.Equal(200, ChatBridgeContract.SnapshotMessageCount);
        Assert.NotNull(typeof(ChatSettings).GetProperty(nameof(ChatSettings.channels)));
        Assert.NotNull(typeof(ChatSettings).GetProperty(nameof(ChatSettings.lastWhisper)));
        Assert.NotNull(typeof(ChatChannelInfo).GetProperty(nameof(ChatChannelInfo.messages)));
        Assert.NotNull(typeof(ChatChannelInfo).GetProperty(nameof(ChatChannelInfo.truncated)));
        Assert.NotNull(typeof(ChatMessageInfo).GetProperty(nameof(ChatMessageInfo.text)));
        Assert.NotNull(typeof(BridgeResponse).GetProperty(nameof(BridgeResponse.chat)));
        Assert.NotNull(typeof(BridgeRequest).GetProperty(nameof(BridgeRequest.receiver)));
    }
}
