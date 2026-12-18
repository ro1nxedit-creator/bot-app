using System;
using System.Globalization;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using RSBot.Core;
using RSBot.Core.Bridge;
using RSBot.Core.Components;
using RSBot.Core.Event;
using RSBot.Statistics.Stats;
using RSBot.Statistics.Stats.Calculators;
using Action = System.Action;

namespace RSBot.Statistics;

internal static class StatisticsBridgeIntegration
{
    private static SynchronizationContext _uiContext;
    private static string _runtimeIdentity;
    private static RSBot.Core.Objects.Player _runtimePlayer;
    private static readonly Dictionary<string, (long SampledAt, string Value)> Samples = new(StringComparer.Ordinal);
    private static long _sessionNumber;
    private static long _sessionStartedAt;

    public static void Register()
    {
        _uiContext = SynchronizationContext.Current;
        StatisticsBridge.GetState = BuildState;
        StatisticsBridge.SetOption = SetOption;
        StatisticsBridge.RunAction = RunAction;
        StatisticsBridge.LastActionError = null;
        StatisticsBridge.LastActionMessage = null;
        EventManager.SubscribeEvent("OnAgentServerDisconnected", new Action(HandleDisconnected));
        EventManager.SubscribeEvent("OnLoadCharacter", new Action(HandleCharacterLoaded));
        EventManager.SubscribeEvent("OnProfileChanged", new Action(HandleCharacterLoaded));
    }

    private static void HandleDisconnected()
    {
        RunOnUi(() =>
        {
            // Calculator instances are process-wide. Never expose their values as
            // belonging to another character after a disconnect/profile switch.
            _runtimeIdentity = null;
            _runtimePlayer = null;
            Samples.Clear();
            _sessionNumber++;
            _sessionStartedAt = 0;
            StatisticsBridge.LastActionError = null;
            StatisticsBridge.LastActionMessage = null;
        });
    }

    private static void HandleCharacterLoaded()
    {
        RunOnUi(() =>
        {
            _runtimeIdentity = null;
            _runtimePlayer = null;
            Samples.Clear();
            _sessionNumber++;
            _sessionStartedAt = 0;
            StatisticsBridge.LastActionError = null;
            StatisticsBridge.LastActionMessage = null;
            if (HasActiveCharacterConfig())
                ResetRuntimeCore();
        });
    }

    internal static void EnsureRuntimeForCurrentView()
    {
        if (!HasActiveCharacterConfig())
            return;
        RunOnUi(EnsureRuntimeCore);
    }

    private static StatisticsSettings BuildState()
    {
        StatisticsSettings state = null;
        RunOnUi(() => state = BuildStateCore());
        return state;
    }

    private static StatisticsSettings BuildStateCore()
    {
        var profileLoaded = HasActiveCharacterConfig();
        var playerReady = profileLoaded;
        if (playerReady)
            EnsureRuntimeCore();

        var statistics = BuildStatistics(playerReady);
        var config = profileLoaded ? PlayerConfig.Profile.Statistics : new RSBot.Core.Config.PlayerConfigProfile.StatisticsConfig();
        return new StatisticsSettings
        {
            profileLoaded = profileLoaded,
            playerReady = playerReady,
            botRunning = Kernel.Bot?.Running ?? false,
            character = playerReady ? Game.Player.Name : string.Empty,
            sessionId = playerReady ? _sessionNumber.ToString(CultureInfo.InvariantCulture) : string.Empty,
            sessionStartedAt = playerReady ? _sessionStartedAt : 0,
            timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
            SPPerHour = config.SPPerHour,
            ItemsPerHour = config.ItemsPerHour,
            KillsPerHour = config.KillsPerHour,
            GoldPerHour = config.GoldPerHour,
            EXPPerHour = config.EXPPerHour,
            SPGained = config.SPGained,
            ItemsPicked = config.ItemsPicked,
            LevelUps = config.LevelUps,
            Kills = config.Kills,
            GoldGained = config.GoldGained,
            EXPGained = config.EXPGained,
            Deaths = config.Deaths,
            BottingTime = config.BottingTime,
            statistics = statistics,
            lastActionError = StatisticsBridge.LastActionError,
            lastActionMessage = StatisticsBridge.LastActionMessage
        };
    }

    private static StatisticInfo[] BuildStatistics(bool playerReady)
    {
        if (CalculatorRegistry.Calculators == null)
            return Array.Empty<StatisticInfo>();

        var groupOrder = new[] { "Player", "Loot", "Enemy", "Bot" };
        return CalculatorRegistry.Calculators
            .OrderBy(calculator => calculator.UpdateType == UpdateType.Static ? 1 : 0)
            .ThenBy(calculator => Array.IndexOf(groupOrder, calculator.Group.ToString()))
            .ThenBy(calculator => calculator.Name, StringComparer.Ordinal)
            .Select(calculator => new StatisticInfo
            {
                name = calculator.Name,
                label = calculator.Label,
                group = calculator.Group.ToString(),
                updateType = calculator.UpdateType.ToString(),
                valueFormat = calculator.ValueFormat,
                value = playerReady && StatisticsBridgeContract.IsOption(calculator.Name) && GetOptionCore(calculator.Name)
                    ? SampleValueCore(calculator) : "—",
                active = playerReady && StatisticsBridgeContract.IsOption(calculator.Name) && GetOptionCore(calculator.Name)
            })
            .ToArray();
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

    // Live calculators advance a rolling one-second bucket on GetValue. Both
    // windows must share one sample, not advance it on every bridge poll.
    private static string SampleValueCore(IStatisticCalculator calculator)
    {
        var now = Stopwatch.GetTimestamp();
        if (Samples.TryGetValue(calculator.Name, out var sample) &&
            StatisticsBridgeContract.SameSampleWindow(now, sample.SampledAt, Stopwatch.Frequency))
            return sample.Value;
        var value = string.Format(CultureInfo.CurrentCulture, calculator.ValueFormat, calculator.GetValue());
        Samples[calculator.Name] = (now, value);
        return value;
    }

    internal static string SampleForOriginalView(IStatisticCalculator calculator)
    {
        if (!HasActiveCharacterConfig()) return "—";
        EnsureRuntimeCore();
        return SampleValueCore(calculator);
    }

    internal static void ResetAllFromOriginal()
    {
        if (HasActiveCharacterConfig()) ResetRuntimeCore();
    }

    internal static void ResetOneFromOriginal(IStatisticCalculator calculator)
    {
        if (!HasActiveCharacterConfig()) return;
        EnsureRuntimeCore();
        calculator.Reset();
        Samples.Remove(calculator.Name);
    }

    private static string GetRuntimeIdentity()
    {
        return (ProfileManager.SelectedProfile ?? string.Empty) + "\n" + (Game.JoinedServer ?? string.Empty) + "\n" + (Game.Player?.Name ?? string.Empty);
    }

    private static void EnsureRuntimeCore()
    {
        var identity = GetRuntimeIdentity();
        if (ReferenceEquals(_runtimePlayer, Game.Player) && string.Equals(_runtimeIdentity, identity, StringComparison.Ordinal))
            return;

        ResetRuntimeCore();
    }

    private static void ResetRuntimeCore()
    {
        foreach (var calculator in CalculatorRegistry.Calculators ?? Enumerable.Empty<IStatisticCalculator>())
            calculator.Reset();

        _runtimeIdentity = GetRuntimeIdentity();
        _runtimePlayer = Game.Player;
        Samples.Clear();
        _sessionNumber++;
        _sessionStartedAt = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
    }

    private static string SetOption(string name, bool value)
    {
        if (!StatisticsBridgeContract.IsOption(name))
            return "Unknown Statistics option: " + name;
        if (!HasActiveCharacterConfig())
            return "Connect a character so this profile's Statistics config is loaded.";

        var expectedPlayer = Game.Player;
        try
        {
            RunOnUi(() =>
            {
                RequireCharacter(expectedPlayer);
                EnsureRuntimeCore();
                SetOptionCore(name, value);
                Samples.Remove(name);
                PlayerConfig.Save();
            });
            StatisticsBridge.LastActionError = null;
            StatisticsBridge.LastActionMessage = "Statistics filters saved for this character.";
            RefreshOriginalView();
            return null;
        }
        catch (Exception ex)
        {
            StatisticsBridge.LastActionError = ex.Message;
            StatisticsBridge.LastActionMessage = null;
            return ex.Message;
        }
    }

    private static void SetOptionCore(string name, bool value)
    {
        var config = PlayerConfig.Profile.Statistics;
        switch (name)
        {
            case "SPPerHour": config.SPPerHour = value; break;
            case "ItemsPerHour": config.ItemsPerHour = value; break;
            case "KillsPerHour": config.KillsPerHour = value; break;
            case "GoldPerHour": config.GoldPerHour = value; break;
            case "EXPPerHour": config.EXPPerHour = value; break;
            case "SPGained": config.SPGained = value; break;
            case "ItemsPicked": config.ItemsPicked = value; break;
            case "LevelUps": config.LevelUps = value; break;
            case "Kills": config.Kills = value; break;
            case "GoldGained": config.GoldGained = value; break;
            case "EXPGained": config.EXPGained = value; break;
            case "Deaths": config.Deaths = value; break;
            case "BottingTime": config.BottingTime = value; break;
        }
    }

    private static bool GetOptionCore(string name)
    {
        var config = PlayerConfig.IsLoaded
            ? PlayerConfig.Profile.Statistics
            : new RSBot.Core.Config.PlayerConfigProfile.StatisticsConfig();
        return name switch
        {
            "SPPerHour" => config.SPPerHour,
            "ItemsPerHour" => config.ItemsPerHour,
            "KillsPerHour" => config.KillsPerHour,
            "GoldPerHour" => config.GoldPerHour,
            "EXPPerHour" => config.EXPPerHour,
            "SPGained" => config.SPGained,
            "ItemsPicked" => config.ItemsPicked,
            "LevelUps" => config.LevelUps,
            "Kills" => config.Kills,
            "GoldGained" => config.GoldGained,
            "EXPGained" => config.EXPGained,
            "Deaths" => config.Deaths,
            "BottingTime" => config.BottingTime,
            _ => false
        };
    }

    private static string RunAction(string action, string statisticName)
    {
        if (!StatisticsBridgeContract.IsAction(action))
            return "Unknown Statistics action: " + action;

        try
        {
            if (action == "refresh")
            {
                StatisticsBridge.LastActionError = null;
                StatisticsBridge.LastActionMessage = "Statistics refreshed.";
                return null;
            }

            if (!HasActiveCharacterConfig())
                return "Connect a character so this profile's Statistics runtime is loaded.";
            if (Game.Player == null || !Game.Ready)
                return "Enter the game before resetting Statistics.";

            var expectedPlayer = Game.Player;
            RunOnUi(() =>
            {
                RequireCharacter(expectedPlayer);
                EnsureRuntimeCore();
                if (action == "resetAll")
                {
                    ResetRuntimeCore();
                    StatisticsBridge.LastActionMessage = "All statistics reset for the current character.";
                }
                else
                {
                    if (!StatisticsBridgeContract.IsValidStatisticName(statisticName))
                        throw new ArgumentException("A valid statistic name is required.");
                    var calculator = CalculatorRegistry.Calculators?.FirstOrDefault(item => string.Equals(item.Name, statisticName, StringComparison.Ordinal));
                    if (calculator == null)
                        throw new ArgumentException("Unknown statistic: " + statisticName);
                    if (!StatisticsBridgeContract.IsOption(statisticName) || !GetOptionCore(statisticName))
                        throw new InvalidOperationException("Enable this statistic before resetting it.");
                    calculator.Reset();
                    Samples.Remove(calculator.Name);
                    StatisticsBridge.LastActionMessage = calculator.Label + " reset for the current character.";
                }
                StatisticsBridge.LastActionError = null;
            });
            RefreshOriginalView();
            return null;
        }
        catch (Exception ex)
        {
            StatisticsBridge.LastActionError = ex.Message;
            StatisticsBridge.LastActionMessage = null;
            return ex.Message;
        }
    }

    private static void RefreshOriginalView()
    {
        var refresh = StatisticsBridge.RefreshView;
        if (refresh == null)
            return;
        RunOnUi(refresh);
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
