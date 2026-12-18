using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;
using RSBot.Core.Components;
using RSBot.Core.Event;

namespace RSBot.Core.Bridge
{
    /// <summary>
    /// سيرفر البريدج - بيشتغل جوه كل نسخة OasisBot على Port مستقل
    /// بيستقبل أوامر JSON من الـ Manager وينفذها على نفس الـ Static الموجود
    /// مثال: {"cmd":"startBot"} / {"cmd":"getStatus"}
    /// </summary>
    public class BridgeServer : IDisposable
    {
        private TcpListener _listener;
        private CancellationTokenSource _cts;
        private readonly List<string> _recentLogs = new();
        private readonly object _logLock = new();
        private bool _disposed;

        public int Port { get; private set; }
        public bool IsRunning { get; private set; }

        public void Start()
        {
            if (IsRunning)
                return;

            _cts = new CancellationTokenSource();
            _listener = new TcpListener(IPAddress.Loopback, 0); // 0 = أي بورت فاضي
            _listener.Start();
            Port = ((IPEndPoint)_listener.LocalEndpoint).Port;
            IsRunning = true;
            BridgeConfig.SetRunning(true);
            BridgeConfig.WritePortFile(Port);

            Log.Notify($"[Bridge] Listening on 127.0.0.1:{Port} (Profile: {ProfileManager.SelectedProfile})");

            // نسجل اللوجز عشان الـ Manager يقدر يقراها
            EventManager.SubscribeEvent("OnAddLog", new Action<string, LogLevel>((msg, level) =>
            {
                lock (_logLock)
                {
                    _recentLogs.Add($"[{DateTime.Now:HH:mm:ss}] [{level}] {msg}");
                    if (_recentLogs.Count > 200)
                        _recentLogs.RemoveAt(0);
                }
            }));

            _ = AcceptLoopAsync(_cts.Token);
        }

        private async Task AcceptLoopAsync(CancellationToken token)
        {
            while (!token.IsCancellationRequested)
            {
                try
                {
                    var client = await _listener.AcceptTcpClientAsync();
                    _ = HandleClientAsync(client, token);
                }
                catch (OperationCanceledException) { break; }
                catch (SocketException) { break; }
                catch (Exception ex)
                {
                    Log.Warn($"[Bridge] Accept error: {ex.Message}");
                    await Task.Delay(500, token);
                }
            }
        }

        private async Task HandleClientAsync(TcpClient client, CancellationToken token)
        {
            using (client)
            using (var stream = client.GetStream())
            using (var reader = new StreamReader(stream, Encoding.UTF8))
            using (var writer = new StreamWriter(stream, Encoding.UTF8) { AutoFlush = true })
            {
                try
                {
                    var line = await reader.ReadLineAsync();
                    if (string.IsNullOrWhiteSpace(line))
                        return;

                    var req = JsonConvert.DeserializeObject<BridgeRequest>(line);
                    var resp = Execute(req);
                    var json = JsonConvert.SerializeObject(resp);
                    await writer.WriteLineAsync(json);
                }
                catch (Exception ex)
                {
                    var err = new BridgeResponse { ok = false, error = ex.Message };
                    try { await writer.WriteLineAsync(JsonConvert.SerializeObject(err)); } catch { }
                }
            }
        }

        private BridgeResponse Execute(BridgeRequest req)
        {
            if (req == null || string.IsNullOrEmpty(req.cmd))
                return new BridgeResponse { ok = false, error = "Empty command" };

            try
            {
                switch (req.cmd)
                {
                    case BridgeCommands.Ping:
                        return new BridgeResponse { ok = true, status = BuildStatus() };

                    case BridgeCommands.GetStatus:
                        return new BridgeResponse { ok = true, status = BuildStatus() };

                    case BridgeCommands.StartBot:
                        if (Kernel.Bot == null)
                            return new BridgeResponse { ok = false, error = "Bot not initialized" };
                        Kernel.Bot.Start();
                        return new BridgeResponse { ok = true, status = BuildStatus() };

                    case BridgeCommands.StopBot:
                        if (Kernel.Bot == null)
                            return new BridgeResponse { ok = false, error = "Bot not initialized" };
                        Kernel.Bot.Stop();
                        return new BridgeResponse { ok = true, status = BuildStatus() };

                    case BridgeCommands.GetBotbases:
                        var names = Kernel.BotbaseManager?.Bots?.Values.Select(b => b.Name).ToArray() ?? Array.Empty<string>();
                        return new BridgeResponse { ok = true, botbases = names, status = BuildStatus() };

                    case BridgeCommands.SetBotbase:
                        // Changing botbase also changes WinForms UI state; do it through the bot UI for now.
                        return new BridgeResponse { ok = false, error = "Change botbase using the bot interface" };

                    case "getGeneral":
                        return new BridgeResponse { ok = true, status = BuildStatus(), general = BuildGeneral() };

                    case "setGeneralNumber":
                        if (req.expectedPid != System.Diagnostics.Process.GetCurrentProcess().Id ||
                            !string.Equals(req.profile, ProfileManager.SelectedProfile, StringComparison.OrdinalIgnoreCase))
                            return new BridgeResponse { ok = false, error = "Profile or process mismatch" };
                        if (!req.number.HasValue || GeneralBridge.SetNumber == null)
                            return new BridgeResponse { ok = false, error = "Value or General view unavailable" };
                        var numberError = GeneralBridge.SetNumber(req.name, req.number.Value);
                        if (numberError != null) return new BridgeResponse { ok = false, error = numberError };
                        return new BridgeResponse { ok = true, status = BuildStatus(), general = BuildGeneral() };

                    case "setGeneral":
                        if (req.expectedPid != System.Diagnostics.Process.GetCurrentProcess().Id ||
                            !string.Equals(req.profile, ProfileManager.SelectedProfile, StringComparison.OrdinalIgnoreCase))
                            return new BridgeResponse { ok = false, error = "Profile or process mismatch" };
                        if (!req.value.HasValue)
                            return new BridgeResponse { ok = false, error = "Missing value" };
                        var setter = GeneralBridge.SetOption;
                        if (setter == null)
                            return new BridgeResponse { ok = false, error = "General view is not ready" };
                        var generalError = setter(req.name, req.value.Value);
                        if (generalError != null)
                            return new BridgeResponse { ok = false, error = generalError };
                        return new BridgeResponse { ok = true, status = BuildStatus(), general = BuildGeneral() };

                    case BridgeCommands.GetLogs:
                        lock (_logLock)
                        {
                            return new BridgeResponse { ok = true, logs = _recentLogs.ToArray(), status = BuildStatus() };
                        }

                    case BridgeCommands.GetCharacter:
                        return new BridgeResponse { ok = true, status = BuildStatus() };

                    case BridgeCommands.Shutdown:
                        _ = Task.Run(async () =>
                        {
                            await Task.Delay(500);
                            try { Kernel.Bot?.Stop(); } catch { }
                            try { Kernel.Proxy?.Shutdown(); } catch { }
                            Environment.Exit(0);
                        });
                        return new BridgeResponse { ok = true };

                    default:
                        return new BridgeResponse { ok = false, error = $"Unknown command: {req.cmd}" };
                }
            }
            catch (Exception ex)
            {
                return new BridgeResponse { ok = false, error = ex.Message };
            }
        }

        private GeneralSettings BuildGeneral()
        {
            var bot = GlobalConfig.Profile.Bot;
            return new GeneralSettings { startBot = bot.StartBot, useReturnScroll = bot.UseReturnScroll,
                hideClient = bot.HideOnStartClient, autoLogin = bot.EnableAutomatedLogin,
                stayConnected = bot.StayConnected,
                trayMinimized = bot.TrayWhenMinimize,
                loginDelayEnabled = bot.EnableLoginDelay,
                waitAfterDcEnabled = bot.EnableWaitAfterDC,
                autoSelect = bot.CharacterAutoSelect,
                autoSelectFirst = bot.CharacterAutoSelectFirst,
                autoSelectHigher = bot.CharacterAutoSelectHigher,
                hidePending = bot.AutoHidePendingWindow,
                queueLogs = bot.PendingEnableQueueLogs,
                queueNotification = bot.EnableQueueNotification,
                staticCaptchaEnabled = bot.EnableStaticCaptcha,
                loginDelay = bot.LoginDelay,
                waitAfterDc = bot.WaitAfterDC,
                queueLeft = bot.QueueLeft,
            };
        }

        private BridgeStatus BuildStatus()
        {
            var player = Game.Player;
            return new BridgeStatus
            {
                profile = ProfileManager.SelectedProfile,
                pid = System.Diagnostics.Process.GetCurrentProcess().Id,
                character = player?.Name ?? "",
                online = player != null && Game.Ready,
                botRunning = Kernel.Bot?.Running ?? false,
                botbase = Kernel.Bot?.Botbase?.Name ?? "",
                hp = player?.Health ?? 0,
                hpMax = player?.MaximumHealth ?? 0,
                mp = player?.Mana ?? 0,
                mpMax = player?.MaximumMana ?? 0,
                level = player?.Level ?? 0,
                gold = player?.Gold ?? 0,
                server = Game.JoinedServer ?? "",
                ready = Game.Ready,
                version = "1.0.0",
                timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds()
            };
        }

        public void Stop()
        {
            if (!IsRunning)
                return;
            IsRunning = false;
            BridgeConfig.SetRunning(false);
            try { _cts?.Cancel(); } catch { }
            try { _listener?.Stop(); } catch { }
            BridgeConfig.RemovePortFile();
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            Stop();
            _cts?.Dispose();
        }
    }
}
