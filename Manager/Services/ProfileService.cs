using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace OasisBot.Manager.Services
{
    /// <summary>
    /// بيقرا الـ Profiles من OasisBot
    /// User/Profiles.json + User/*.json
    /// </summary>
    public static class ProfileService
    {
        public static string GetBotDirectory()
        {
            // الـ Manager بيشتغل جنب OasisBot.exe أو في نفس الفولدر
            // بنجرب كذا مكان
            var candidates = new[]
            {
                AppDomain.CurrentDomain.BaseDirectory,
                Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "OasisBot"),
                Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "..", "OasisBot"),
                @"C:\OasisBot",
            };

            foreach (var c in candidates)
            {
                var full = Path.GetFullPath(c);
                if (File.Exists(Path.Combine(full, "OasisBot.exe")))
                    return full;
            }
            return AppDomain.CurrentDomain.BaseDirectory;
        }

        public static List<string> GetProfiles(string botDir)
        {
            var result = new List<string>();
            try
            {
                var profilesFile = Path.Combine(botDir, "User", "Profiles.json");
                if (File.Exists(profilesFile))
                {
                    var json = File.ReadAllText(profilesFile);
                    var obj = JObject.Parse(json);
                    var arr = obj["Profiles"] as JArray;
                    if (arr != null)
                    {
                        foreach (var p in arr)
                            result.Add(p.ToString());
                    }
                }

                // لو مفيش Profiles.json، نجيب من ملفات User/*.json
                var userDir = Path.Combine(botDir, "User");
                if (result.Count == 0 && Directory.Exists(userDir))
                {
                    foreach (var f in Directory.GetFiles(userDir, "*.json"))
                    {
                        var name = Path.GetFileNameWithoutExtension(f);
                        if (!name.Equals("Profiles", StringComparison.OrdinalIgnoreCase) &&
                            !name.Equals("Settings", StringComparison.OrdinalIgnoreCase))
                            result.Add(name);
                    }
                }

                if (result.Count == 0)
                    result.Add("Default");
            }
            catch { result.Add("Default"); }

            return result.Distinct().ToList();
        }

        // Never trust a port file by itself: it can outlive the bot process.
        public static int ReadBridgePort(string botDir, string profile, int processId)
        {
            try
            {
                var file = Path.Combine(botDir, "User", profile, "bridge.json");
                var info = JObject.Parse(File.ReadAllText(file));
                if ((int?)info["pid"] != processId ||
                    !string.Equals((string)info["profile"], profile, StringComparison.OrdinalIgnoreCase))
                    return 0;
                var port = (int?)info["port"] ?? 0;
                return port >= 1 && port <= 65535 ? port : 0;
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is JsonException || ex is ArgumentException || ex is InvalidCastException || ex is OverflowException)
            {
                return 0;
            }
        }
    }
}
