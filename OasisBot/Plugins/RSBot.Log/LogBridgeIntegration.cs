using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using RSBot.Core;
using RSBot.Core.Bridge;
using RSBot.Core.Components;
using RSBot.Core.Event;
using Action = System.Action;

namespace RSBot.Log;

internal static class LogBridgeIntegration
{
    private static SynchronizationContext _uiContext;
    private static readonly object HistorySync = new object();
    private static readonly Queue<LogEntryInfo> Entries = new Queue<LogEntryInfo>();
    private static long _sequence;
    private static long _totalCount;
    private static bool _enabled = true;
    private static bool _normal = true;
    private static bool _debug = true;
    private static bool _warning = true;
    private static bool _error = true;

    public static void Register()
    {
        _uiContext = SynchronizationContext.Current;
        _enabled = GlobalConfig.Profile.Bot.EnableLog;
        _debug = Kernel.Debug;
        LogBridge.GetState = BuildState;
        LogBridge.SetOption = SetOption;
        LogBridge.RunAction = RunAction;
        LogBridge.LastActionError = null;
        LogBridge.LastActionMessage = null;
        EventManager.SubscribeEvent("OnAddLog", new Action<string, LogLevel>(Record));
        EventManager.SubscribeEvent("OnAgentServerDisconnected", new Action(ResetSession));
        EventManager.SubscribeEvent("OnLoadCharacter", new Action(ResetSession));
        EventManager.SubscribeEvent("OnProfileChanged", new Action(ResetSession));
        RefreshOriginalView();
    }

    private static void Record(string message, LogLevel level)
    {
        if (string.IsNullOrEmpty(message)) return;
        if (message.Length > LogBridgeContract.MaxMessageLength)
            message = message.Substring(0, LogBridgeContract.MaxMessageLength - 1) + "…";
        // OnAddLog is raised from arbitrary threads, including threads the UI
        // may be waiting for. Never synchronously marshal diagnostics to UI.
        lock (HistorySync)
        {
            _sequence++;
            _totalCount++;
            Entries.Enqueue(new LogEntryInfo
            {
                sequence = _sequence,
                timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                level = LogBridgeContract.NormalizeLevel(level.ToString()),
                message = message,
                text = $"[{DateTime.Now:HH:mm:ss}] [{level}] {message}"
            });
            while (Entries.Count > LogBridgeContract.MaxRetainedEntries)
                Entries.Dequeue();
        }
    }

    private static void ResetSession()
    {
        RunOnUi(() =>
        {
            lock (HistorySync)
            {
                Entries.Clear();
                _sequence = 0;
                _totalCount = 0;
            }
            _enabled = GlobalConfig.Profile.Bot.EnableLog;
            LogBridge.LastActionError = null;
            LogBridge.LastActionMessage = null;
            ClearOriginalView();
            RefreshOriginalView();
        });
    }

    private static LogSettings BuildState()
    {
        LogSettings state = null;
        RunOnUi(() => state = BuildStateCore());
        return state;
    }

    private static LogSettings BuildStateCore()
    {
        var playerReady = PlayerConfig.IsLoaded && Game.Player != null && Game.Ready &&
            string.Equals(PlayerConfig.LoadedCharacter, Game.Player.Name, StringComparison.OrdinalIgnoreCase) &&
            string.Equals(PlayerConfig.LoadedServer, Game.JoinedServer, StringComparison.OrdinalIgnoreCase);
        LogEntryInfo[] entries;
        int total;
        lock (HistorySync)
        {
            total = (int)Math.Min(_totalCount, int.MaxValue);
            entries = Entries.TakeLast(LogBridgeContract.SnapshotEntryCount).ToArray();
        }
        return new LogSettings
        {
            profileLoaded = true,
            playerReady = playerReady,
            botRunning = Kernel.Bot?.Running ?? false,
            debugMode = Kernel.Debug,
            enabled = _enabled,
            normal = _normal,
            debug = _debug,
            warning = _warning,
            error = _error,
            character = playerReady ? Game.Player.Name : string.Empty,
            logDirectory = GetLogDirectory(),
            totalCount = total,
            truncated = total > entries.Length,
            entries = entries,
            lastActionError = LogBridge.LastActionError,
            lastActionMessage = LogBridge.LastActionMessage
        };
    }

    private static string SetOption(string name, bool value, string expectedProfile)
    {
        if (!LogBridgeContract.IsOption(name)) return "Unknown log option: " + name;
        if (name.Equals("debug", StringComparison.OrdinalIgnoreCase) && !Kernel.Debug)
            return "Debug logging is available only in debug mode.";
        try
        {
            RunOnUi(() =>
            {
                if (!string.Equals(expectedProfile, ProfileManager.SelectedProfile, StringComparison.OrdinalIgnoreCase))
                    throw new InvalidOperationException("Profile changed; reload and try again.");
                var key = name.ToLowerInvariant();
                if (key == "enabled")
                {
                    _enabled = value;
                    GlobalConfig.Profile.Bot.EnableLog = value;
                    GlobalConfig.Save();
                }
                else if (key == "normal") _normal = value;
                else if (key == "debug") _debug = value;
                else if (key == "warning") _warning = value;
                else if (key == "error") _error = value;
                RefreshOriginalView();
            });
            LogBridge.LastActionError = null;
            LogBridge.LastActionMessage = "Log display updated.";
            return null;
        }
        catch (Exception ex)
        {
            LogBridge.LastActionError = ex.Message;
            LogBridge.LastActionMessage = null;
            return ex.Message;
        }
    }

    private static string RunAction(string action, string expectedProfile)
    {
        if (!LogBridgeContract.IsAction(action)) return "Unknown Log action: " + action;
        try
        {
            RunOnUi(() =>
            {
                if (!string.Equals(expectedProfile, ProfileManager.SelectedProfile, StringComparison.OrdinalIgnoreCase))
                    throw new InvalidOperationException("Profile changed; reload and try again.");
                if (LogBridgeContract.ShouldClearHistory(action))
                {
                    lock (HistorySync)
                    {
                        Entries.Clear();
                        _sequence = 0;
                        _totalCount = 0;
                    }
                    ClearOriginalView();
                }
            });
            LogBridge.LastActionError = null;
            LogBridge.LastActionMessage = action.Equals("clear", StringComparison.OrdinalIgnoreCase)
                ? "Log history cleared."
                : "Log refreshed.";
            return null;
        }
        catch (Exception ex)
        {
            LogBridge.LastActionError = ex.Message;
            LogBridge.LastActionMessage = null;
            return ex.Message;
        }
    }

    public static void ClearFromOriginal()
    {
        RunAction("clear", ProfileManager.SelectedProfile);
    }

    public static void SetFiltersFromView(bool enabled, bool normal, bool debug, bool warning, bool error)
    {
        _enabled = enabled;
        _normal = normal;
        _debug = debug;
        _warning = warning;
        _error = error;
    }

    public static (bool Enabled, bool Normal, bool Debug, bool Warning, bool Error) GetFilters()
        => (_enabled, _normal, _debug, _warning, _error);

    public static string GetLogDirectory()
    {
        var folder = Game.Player == null ? "Environment" : $"{ProfileManager.SelectedProfile}-{Game.Player.Name}";
        return Path.Combine(Kernel.BasePath, "User", "Logs", folder);
    }

    public static void RefreshOriginalView()
    {
        if (LogBridge.RefreshView == null) return;
        RunOnUi(LogBridge.RefreshView);
    }

    private static void ClearOriginalView()
    {
        if (LogBridge.RefreshView != null)
            Views.View.Instance.ClearFromBridge();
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
        if (error != null) throw error;
    }
}
