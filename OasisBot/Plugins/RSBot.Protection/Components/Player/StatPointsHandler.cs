using System;
using System.Threading;
using System.Threading.Tasks;
using RSBot.Core;
using RSBot.Core.Event;
using RSBot.Core.Network;

namespace RSBot.Protection.Components.Player;

public class StatPointsHandler
{
    public static volatile bool CancellationRequested;
    private static readonly object RunningLock = new();
    private static bool _isRunning;

    public static bool IsRunning
    {
        get { lock (RunningLock) return _isRunning; }
    }

    public static event Action<bool> RunningChanged;

    /// <summary>
    ///     Initializes this instance.
    /// </summary>
    public static void Initialize()
    {
        SubscribeEvents();
    }

    /// <summary>
    ///     Subscribes the events.
    /// </summary>
    private static void SubscribeEvents()
    {
        EventManager.SubscribeEvent("OnLevelUp", new Action<byte>(OnPlayerLevelUp));
    }

    /// <summary>
    ///     Cores the on player level up.
    /// </summary>
    private static void OnPlayerLevelUp(byte oldLevel)
    {
        var enabledIfBotIsStopped = PlayerConfig.Profile.Protection.IncreaseWhenBotStopped;
        if (!Kernel.Bot.Running && !enabledIfBotIsStopped)
            return;

        var levelUps = Game.Player.Level - oldLevel;

        TryStart(levelUps);
    }

    // Reserve synchronously before scheduling so the original view and Manager
    // cannot both report success or clear a cancellation for the same batch.
    public static bool TryStart(int stepCount)
    {
        var player = Game.Player;
        if (stepCount <= 0 || !Game.Ready || player == null)
            return false;
        lock (RunningLock)
        {
            if (_isRunning)
                return false;
            CancellationRequested = false;
            _isRunning = true;
        }
        Task.Run(() => IncreaseStatPoints(stepCount, player));
        return true;
    }

    private static void IncreaseStatPoints(int stepCount, RSBot.Core.Objects.Player player)
    {
        try
        {
            RunningChanged?.Invoke(true);
            if (CancellationRequested || !Game.Ready || !ReferenceEquals(Game.Player, player))
                return;
            var incStr = PlayerConfig.Profile.Protection.AutoIncreaseStr;
            var incInt = PlayerConfig.Profile.Protection.AutoIncreaseInt;

            var numStr = PlayerConfig.Profile.Protection.PointsToStr;
            var numInt = PlayerConfig.Profile.Protection.PointsToInt;

            for (var iLevelUp = 0; iLevelUp < stepCount; iLevelUp++)
            {
                if (CancellationRequested || !Game.Ready || !ReferenceEquals(Game.Player, player))
                    return;
                if (incStr && numStr > 0)
                    for (var i = 0; i < numStr; i++)
                    {
                        if (CancellationRequested || !Game.Ready || !ReferenceEquals(Game.Player, player))
                            return;

                        Log.Notify($"Auto. increasing stat STR to {Game.Player.Strength + 1}");

                        IncreaseStr();

                        //Make sure the user has time to cancel, otherwise it's just too fast (but would still work due to the callback await)
                        Thread.Sleep(500);
                    }

                if (incInt && numInt > 0)
                    for (var i = 0; i < numInt; i++)
                    {
                        if (CancellationRequested || !Game.Ready || !ReferenceEquals(Game.Player, player))
                            return;

                        Log.Notify($"Auto. increasing stat INT to {Game.Player.Intelligence + 1}");

                        IncreaseInt();

                        Thread.Sleep(500);
                    }
            }
        }
        finally
        {
            CancellationRequested = false;
            lock (RunningLock)
                _isRunning = false;
            RunningChanged?.Invoke(false);
        }
    }

    /// <summary>
    ///     Sends the STR increase packet to the server
    /// </summary>
    private static void IncreaseStr()
    {
        if (Game.Player.StatPoints == 0)
        {
            Log.Debug("Could not invest stat point: The player does not have enough points to invest.");

            return;
        }

        var callback = new AwaitCallback(null, 0xB050);

        var packet = new Packet(0x7050);

        PacketManager.SendPacket(packet, PacketDestination.Server, callback);
        callback.AwaitResponse(1000);
    }

    /// <summary>
    ///     Sends the INT increase packet to the server
    /// </summary>
    private static void IncreaseInt()
    {
        if (Game.Player.StatPoints == 0)
        {
            Log.Debug("Could not invest stat point: The player does not have enough points to invest.");

            return;
        }

        var callback = new AwaitCallback(null, 0xB051);

        var packet = new Packet(0x7051);

        PacketManager.SendPacket(packet, PacketDestination.Server, callback);
        callback.AwaitResponse(1000);
    }
}
