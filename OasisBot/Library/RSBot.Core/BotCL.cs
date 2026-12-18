using System.Linq;
using RSBot.Core.Bridge;
using RSBot.Core.Components;

namespace RSBot.Core
{
    public class BotCL
    {
        public static void Initialize(string profile)
        {
            ProfileManager.SetSelectedProfile(profile);
            GlobalConfig.Load();
            Kernel.Initialize();
            Game.Initialize();
            Game.InitializeArchiveFiles();
            Game.ReferenceManager.Load();
            Kernel.PluginManager.LoadAssemblies(true);
            Kernel.BotbaseManager.LoadAssemblies(true);

            var botName = GlobalConfig.Profile.Bot.BotbaseName;
            var selectedBotbase = Kernel.BotbaseManager.Bots.FirstOrDefault(bot => bot.Value.Name == botName);
            if (selectedBotbase.Value != null)
            {
                Kernel.Bot.SetBotbase(selectedBotbase.Value);
            }
            else
            {
                var fallback = Kernel.BotbaseManager.Bots.FirstOrDefault();
                if (fallback.Value != null)
                    Kernel.Bot.SetBotbase(fallback.Value);
            }

            LoadExtensions();

            //---- Bridge (Manager control - headless) -----
            try
            {
                var bridge = new BridgeServer();
                bridge.Start();
                BridgeHolder.Instance = bridge;
            }
            catch (System.Exception ex)
            {
                Log.Warn($"[Bridge] Failed to start: {ex.Message}");
            }
        }

        private static class BridgeHolder
        {
            public static BridgeServer Instance;
        }

        public static void LoadExtensions()
        {
            foreach (var plugin in Kernel.PluginManager.Extensions.Values)
                plugin.Initialize();
        }
    }
}
