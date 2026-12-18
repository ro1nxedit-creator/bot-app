using System;
using System.ComponentModel;
using System.IO;
using System.Windows.Forms;
using RSBot.Core;
using RSBot.Core.Event;
using RSBot.Core.Bridge;
using RSBot.Core.Objects;
using SDUI.Controls;
using Action = System.Action;

namespace RSBot.Chat.Views;

[ToolboxItem(false)]
public partial class Main : DoubleBufferedControl
{
    public Main()
    {
        InitializeComponent();
        ChatBridge.RefreshView = RefreshFromBridge;
        SubscribeEvents();
    }

    public void RefreshFromBridge()
    {
        if (InvokeRequired)
        {
            Invoke(new Action(RefreshFromBridge));
            return;
        }

        if (PlayerConfig.IsLoaded && !txtRecievePrivate.Focused)
            txtRecievePrivate.Text = PlayerConfig.Profile.LastWhisper ?? string.Empty;
    }

    public void ClearAllFromBridge()
    {
        if (InvokeRequired)
        {
            Invoke(new Action(ClearAllFromBridge));
            return;
        }

        txtAll.ResetText();
        txtPrivate.ResetText();
        txtParty.ResetText();
        txtGuild.ResetText();
        txtUnion.ResetText();
        txtAcademy.ResetText();
        txtGlobal.ResetText();
        txtStall.ResetText();
        UniqueText.ResetText();
    }

    public void ClearChannelFromBridge(string channel)
    {
        if (InvokeRequired)
        {
            Invoke(new Action<string>(ClearChannelFromBridge), channel);
            return;
        }

        var box = channel?.ToLowerInvariant() switch
        {
            "all" => txtAll,
            "private" => txtPrivate,
            "party" => txtParty,
            "guild" => txtGuild,
            "union" => txtUnion,
            "academy" => txtAcademy,
            "global" => txtGlobal,
            "stall" => txtStall,
            "unique" => UniqueText,
            _ => null
        };
        box?.ResetText();
    }

    public void AppendUnique(string message)
    {
        if (InvokeRequired)
        {
            Invoke(new Action<string>(AppendUnique), message);
            return;
        }

        UniqueText.Write(message);
        ChatBridgeIntegration.RecordUnique(message);
    }

    private void SubscribeEvents()
    {
        EventManager.SubscribeEvent("OnMessageReceived", AppendMessage);
        EventManager.SubscribeEvent("OnEnterGame", new Action(RefreshFromBridge));
    }

    /// <summary>
    ///     Sends the chat message.
    /// </summary>
    /// <param name="sender">The sender.</param>
    private void SendChatMessage(Control sender)
    {
        if (!Enum.TryParse<ChatType>(sender.Tag.ToString(), out var chatType))
            return;

        ChatManager.Send(chatType, sender.Text, txtRecievePrivate.Text);
    }

    /// <summary>
    ///     Appends the message.
    /// </summary>
    /// <param name="message">The message.</param>
    /// <param name="sender">The sender.</param>
    /// <param name="type">The type.</param>
    public void AppendMessage(string message, string sender, ChatType type)
    {
        if (this.InvokeRequired)
        {
            this.Invoke(new Action<string, string, ChatType>(AppendMessage), message, sender, type);
            return;
        }

        ChatBridgeIntegration.RecordMessage(message, sender, type);
        message = $"({sender}): {message}";

        switch (type)
        {
            case ChatType.Academy:
                txtAcademy.Write(message);
                break;

            case ChatType.All:
                txtAll.Write(message);
                break;

            case ChatType.AllGM:
                txtAll.Write(message);
                break;

            case ChatType.Global:
                txtGlobal.Write(message);
                break;

            case ChatType.Guild:
                txtGuild.Write(message);
                break;

            case ChatType.Notice:
                txtGlobal.Write(message);
                break;

            case ChatType.Npc:
                txtAll.Write(message);
                break;

            case ChatType.Party:
                txtParty.Write(message);
                break;

            case ChatType.Private:
                txtPrivate.Write(message);
                break;

            case ChatType.Union:
                txtUnion.Write(message);
                break;

            case ChatType.Stall:
                txtStall.Write(message);
                break;
        }
    }

    /// <summary>
    ///     Messages the preview key down.
    /// </summary>
    /// <param name="sender">The sender.</param>
    /// <param name="e">The <see cref="PreviewKeyDownEventArgs" /> instance containing the event data.</param>
    private void MessagePreviewKeyDown(object sender, PreviewKeyDownEventArgs e)
    {
        if (e.KeyCode != Keys.Enter)
            return;
        SendChatMessage((Control)sender);
        ((Control)sender).ResetText();
    }
}
