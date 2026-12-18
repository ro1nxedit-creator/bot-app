using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using RSBot.Core;
using RSBot.Core.Bridge;
using RSBot.Core.Event;
using RSBot.Core.Objects;
using Action = System.Action;

namespace RSBot.Chat;

internal static class ChatBridgeIntegration
{
    private sealed class ChannelHistory
    {
        public readonly Queue<ChatMessageInfo> Messages = new Queue<ChatMessageInfo>();
        public long TotalCount;
    }

    private static SynchronizationContext _uiContext;
    private static readonly object HistorySync = new object();
    private static readonly Dictionary<string, ChannelHistory> Histories = new Dictionary<string, ChannelHistory>(StringComparer.OrdinalIgnoreCase);
    private static long _sequence;

    public static void Register()
    {
        _uiContext = SynchronizationContext.Current;
        ChatBridge.GetState = BuildState;
        ChatBridge.Send = Send;
        ChatBridge.RunAction = RunAction;
        ChatBridge.LastActionError = null;
        ChatBridge.LastActionMessage = null;
        EventManager.SubscribeEvent("OnAgentServerDisconnected", new Action(HandleDisconnected));
        EventManager.SubscribeEvent("OnLoadCharacter", new Action(HandleDisconnected));
        EventManager.SubscribeEvent("OnProfileChanged", new Action(HandleDisconnected));
    }

    private static void HandleDisconnected()
    {
        RunOnUi(() =>
        {
            lock (HistorySync)
            {
                Histories.Clear();
                _sequence = 0;
            }
            ChatBridge.LastActionError = null;
            ChatBridge.LastActionMessage = null;
            ClearOriginalView();
        });
    }

    private static ChatSettings BuildState()
    {
        ChatSettings state = null;
        RunOnUi(() => state = BuildStateCore());
        return state;
    }

    private static ChatSettings BuildStateCore()
    {
        var profileLoaded = HasActiveCharacterConfig();
        var playerReady = profileLoaded;
        return new ChatSettings
        {
            profileLoaded = profileLoaded,
            playerReady = playerReady,
            character = playerReady ? Game.Player.Name : string.Empty,
            lastWhisper = profileLoaded ? PlayerConfig.Profile.LastWhisper ?? string.Empty : string.Empty,
            timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
            channels = BuildChannels(playerReady),
            lastActionError = ChatBridge.LastActionError,
            lastActionMessage = ChatBridge.LastActionMessage
        };
    }

    private static ChatChannelInfo[] BuildChannels(bool playerReady)
    {
        var result = new List<ChatChannelInfo>();
        foreach (var key in ChatBridgeContract.ChannelNames)
        {
            ChannelHistory history;
            ChatMessageInfo[] messages;
            long total;
            lock (HistorySync)
            {
                history = null;
                if (playerReady) Histories.TryGetValue(key, out history);
                total = history?.TotalCount ?? 0;
                messages = history?.Messages.Reverse().Take(ChatBridgeContract.SnapshotMessageCount).Reverse().ToArray()
                    ?? Array.Empty<ChatMessageInfo>();
            }

            result.Add(new ChatChannelInfo
            {
                key = key,
                name = GetChannelName(key),
                canSend = ChatBridgeContract.CanSend(key),
                totalCount = (int)Math.Min(total, int.MaxValue),
                truncated = total > messages.Length,
                messages = messages
            });
        }
        return result.ToArray();
    }

    private static string GetChannelName(string key)
    {
        return key switch
        {
            "all" => "All",
            "private" => "Private",
            "party" => "Party",
            "guild" => "Guild",
            "union" => "Union",
            "academy" => "Academy",
            "global" => "Global / Notice",
            "stall" => "Stall",
            "unique" => "Unique",
            _ => key
        };
    }

    public static void RecordMessage(string message, string sender, ChatType type)
    {
        var channel = type switch
        {
            ChatType.Academy => "academy",
            ChatType.All or ChatType.AllGM or ChatType.Npc => "all",
            ChatType.Global or ChatType.Notice => "global",
            ChatType.Guild => "guild",
            ChatType.Party => "party",
            ChatType.Private => "private",
            ChatType.Union => "union",
            ChatType.Stall => "stall",
            _ => null
        };
        if (channel == null)
            return;

        Record(channel, sender ?? string.Empty, message ?? string.Empty);
    }

    public static void RecordUnique(string message)
    {
        Record("unique", "Unique", message ?? string.Empty);
    }

    private static void Record(string channel, string sender, string message)
    {
        if (!HasActiveCharacterConfig()) return;
        sender = ChatBridgeContract.LimitHistoryText(sender, ChatBridgeContract.MaxReceiverLength);
        message = ChatBridgeContract.LimitHistoryText(message, ChatBridgeContract.MaxStoredMessageLength);
        lock (HistorySync)
        {
            if (!Histories.TryGetValue(channel, out var history))
            {
                history = new ChannelHistory();
                Histories[channel] = history;
            }

            history.TotalCount++;
            history.Messages.Enqueue(new ChatMessageInfo
            {
                sequence = ++_sequence,
                timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                channel = channel,
                sender = sender,
                message = message,
                text = $"({sender}): {message}"
            });

            while (history.Messages.Count > ChatBridgeContract.MaxMessagesPerChannel)
                history.Messages.Dequeue();
        }
    }

    private static bool HasActiveCharacterConfig() =>
        PlayerConfig.IsLoaded && Game.Ready && Game.Player != null &&
        string.Equals(PlayerConfig.LoadedCharacter, Game.Player.Name, StringComparison.OrdinalIgnoreCase) &&
        string.Equals(PlayerConfig.LoadedServer, Game.JoinedServer, StringComparison.OrdinalIgnoreCase);

    private static void RequireCharacter(RSBot.Core.Objects.Player expected)
    {
        if (!HasActiveCharacterConfig() || !ReferenceEquals(expected, Game.Player))
            throw new InvalidOperationException("Character changed or disconnected; reconnect and try again.");
    }

    private static string Send(string channel, string message, string receiver)
    {
        if (!ChatBridgeContract.IsChannel(channel))
            return "Unknown chat channel: " + channel;
        if (!ChatBridgeContract.CanSend(channel))
            return "This chat channel is read-only.";
        if (!ChatBridgeContract.IsValidMessage(message))
            return "Chat messages must be single-line text no longer than " + ChatBridgeContract.MaxMessageLength + " characters.";

        var normalizedChannel = channel.ToLowerInvariant();
        var normalizedReceiver = receiver?.Trim();
        if (!ChatBridgeContract.IsValidReceiver(normalizedReceiver, normalizedChannel == "private"))
            return normalizedChannel == "private"
                ? "A valid private-message recipient is required."
                : "The private-message recipient is invalid.";
        if (!HasActiveCharacterConfig())
            return "Connect a character so this profile's Chat runtime is loaded.";
        if (Game.Player == null || !Game.Ready)
            return "Enter the game before sending chat.";

        var expectedPlayer = Game.Player;
        try
        {
            RunOnUi(() =>
            {
                RequireCharacter(expectedPlayer);
                if (normalizedChannel == "global" && Game.Player.Inventory.GetItem(new TypeIdFilter(3, 3, 3, 5)) == null)
                    throw new InvalidOperationException("Global chat item not found in the character inventory.");

                var type = (ChatType)ChatBridgeContract.GetChatTypeValue(normalizedChannel);
                ChatManager.Send(type, message, normalizedChannel == "private" ? normalizedReceiver : null);
            });
            ChatBridge.LastActionError = null;
            ChatBridge.LastActionMessage = "Chat request sent to " + GetChannelName(normalizedChannel) + ".";
            RefreshOriginalView();
            return null;
        }
        catch (Exception ex)
        {
            ChatBridge.LastActionError = ex.Message;
            ChatBridge.LastActionMessage = null;
            return ex.Message;
        }
    }

    private static string RunAction(string action, string channel)
    {
        if (!ChatBridgeContract.IsAction(action))
            return "Unknown Chat action: " + action;

        try
        {
            if (action.Equals("refresh", StringComparison.OrdinalIgnoreCase))
            {
                ChatBridge.LastActionError = null;
                ChatBridge.LastActionMessage = "Chat refreshed.";
                return null;
            }

            if (!HasActiveCharacterConfig())
                return "Connect a character before clearing chat.";
            var expectedPlayer = Game.Player;
            var clearAll = action.Equals("clearAll", StringComparison.OrdinalIgnoreCase);
            if (!clearAll && !ChatBridgeContract.IsChannel(channel))
                return "A valid chat channel is required.";

            RunOnUi(() =>
            {
                RequireCharacter(expectedPlayer);
                lock (HistorySync)
                {
                    if (clearAll)
                        Histories.Clear();
                    else
                        Histories.Remove(channel.ToLowerInvariant());
                }
                if (clearAll)
                    ClearOriginalView();
                else
                    ClearOriginalChannel(channel);
            });
            ChatBridge.LastActionError = null;
            ChatBridge.LastActionMessage = clearAll ? "All chat conversations cleared." : GetChannelName(channel) + " conversation cleared.";
            return null;
        }
        catch (Exception ex)
        {
            ChatBridge.LastActionError = ex.Message;
            ChatBridge.LastActionMessage = null;
            return ex.Message;
        }
    }

    private static void RefreshOriginalView()
    {
        var refresh = ChatBridge.RefreshView;
        if (refresh != null)
            RunOnUi(refresh);
    }

    private static void ClearOriginalView()
    {
        if (ChatBridge.RefreshView == null)
            return;
        Views.View.Instance.ClearAllFromBridge();
    }

    private static void ClearOriginalChannel(string channel)
    {
        if (ChatBridge.RefreshView == null)
            return;
        Views.View.Instance.ClearChannelFromBridge(channel);
    }

    private static void RunOnUi(Action action)
    {
        if (_uiContext == null || ReferenceEquals(_uiContext, SynchronizationContext.Current))
        {
            action();
            return;
        }

        Exception error = null;
        _uiContext.Send(_ =>
        {
            try { action(); }
            catch (Exception ex) { error = ex; }
        }, null);
        if (error != null)
            throw error;
    }
}
