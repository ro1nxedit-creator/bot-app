using System;
using System.IO;
using RSBot.Core.Components;

namespace RSBot.Core.Bridge
{
    /// <summary>
    /// إعدادات البريدج - Port مستقل لكل Profile
    /// البورت بيختاره الويندوز تلقائياً (0 = أي بورت فاضي)
    /// وبعدين بنكتبه في ملف عشان الـ Manager يعرف يتصل
    /// </summary>
    public static class BridgeConfig
    {
        public static int Port { get; private set; }
        public static bool IsRunning { get; private set; }

        public static string GetBridgePortFile()
        {
            var profile = ProfileManager.SelectedProfile ?? "Default";
            var dir = Path.Combine(Kernel.BasePath, "User", profile);
            return Path.Combine(dir, "bridge.port");
        }

        public static string GetBridgeInfoFile()
        {
            var profile = ProfileManager.SelectedProfile ?? "Default";
            var dir = Path.Combine(Kernel.BasePath, "User", profile);
            return Path.Combine(dir, "bridge.json");
        }

        public static void WritePortFile(int port)
        {
            Port = port;
            try
            {
                var file = GetBridgePortFile();
                var dir = Path.GetDirectoryName(file);
                if (!Directory.Exists(dir))
                    Directory.CreateDirectory(dir);
                File.WriteAllText(file, port.ToString());

                var infoFile = GetBridgeInfoFile();
                var profile = ProfileManager.SelectedProfile ?? "Default";
                var json = Newtonsoft.Json.JsonConvert.SerializeObject(new { profile, port, pid = System.Diagnostics.Process.GetCurrentProcess().Id, time = DateTime.UtcNow });
                File.WriteAllText(infoFile, json);
            }
            catch (Exception ex)
            {
                Log.Warn($"[Bridge] Could not write port file: {ex.Message}");
            }
        }

        public static void RemovePortFile()
        {
            try
            {
                var file = GetBridgePortFile();
                if (File.Exists(file))
                    File.Delete(file);
                var info = GetBridgeInfoFile();
                if (File.Exists(info))
                    File.Delete(info);
            }
            catch { }
        }

        public static void SetRunning(bool running)
        {
            IsRunning = running;
        }
    }
}
