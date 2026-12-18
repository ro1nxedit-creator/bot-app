using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Forms.Integration;
using System.Windows.Threading;
using OasisBot.Manager.Models;
using OasisBot.Manager.Services;
using OasisBot.Manager.Views;
using Forms = System.Windows.Forms;

namespace OasisBot.Manager
{
    public partial class MainWindow : Wpf.Ui.Controls.FluentWindow
    {
        [DllImport("user32.dll", SetLastError = true)] static extern IntPtr SetParent(IntPtr child, IntPtr parent);
        [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr hwnd, int index);
        [DllImport("user32.dll", SetLastError = true)] static extern int SetWindowLong(IntPtr hwnd, int index, int value);
        [DllImport("user32.dll")] static extern IntPtr GetWindowDpiAwarenessContext(IntPtr hwnd);
        [DllImport("kernel32.dll")] static extern uint GetCurrentThreadId();
        [DllImport("user32.dll", SetLastError = true)] [return: MarshalAs(UnmanagedType.Bool)]
        static extern bool AttachThreadInput(uint first, uint second, bool attach);
        [DllImport("user32.dll")] [return: MarshalAs(UnmanagedType.Bool)] static extern bool AreDpiAwarenessContextsEqual(IntPtr first, IntPtr second);
        [DllImport("user32.dll")] static extern bool MoveWindow(IntPtr hwnd, int x, int y, int width, int height, bool repaint);
        [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr hwnd, int command);
        private readonly Dictionary<string, Process> processes = new Dictionary<string, Process>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, IntPtr> embeddedWindows = new Dictionary<string, IntPtr>(StringComparer.OrdinalIgnoreCase);
        private uint attachedBotThread;
        private readonly Dictionary<string, WindowsFormsHost> botHosts = new Dictionary<string, WindowsFormsHost>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, AccountDashboard> dashboards = new Dictionary<string, AccountDashboard>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, GeneralPage> generalPages = new Dictionary<string, GeneralPage>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, TrainingPage> trainingPages = new Dictionary<string, TrainingPage>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, SkillsPage> skillsPages = new Dictionary<string, SkillsPage>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, ProtectionPage> protectionPages = new Dictionary<string, ProtectionPage>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, PartyPage> partyPages = new Dictionary<string, PartyPage>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, InventoryPage> inventoryPages = new Dictionary<string, InventoryPage>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, ItemsPage> itemsPages = new Dictionary<string, ItemsPage>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, MapPage> mapPages = new Dictionary<string, MapPage>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, StatisticsPage> statisticsPages = new Dictionary<string, StatisticsPage>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, ChatPage> chatPages = new Dictionary<string, ChatPage>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, LogPage> logPages = new Dictionary<string, LogPage>(StringComparer.OrdinalIgnoreCase);
        private string currentPage = "original";
        private readonly Dictionary<string, int> generalRevisions = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> generalRequests = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, int> trainingRevisions = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> trainingRequests = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, int> skillsRevisions = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> skillsRequests = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> skillIconRequests = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, int> protectionRevisions = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> protectionRequests = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, int> partyRevisions = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> partyRequests = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, int> inventoryRevisions = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> inventoryRequests = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, int> itemsRevisions = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> itemsRequests = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, int> mapRevisions = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> mapRequests = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> mapImageRequests = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, int> statisticsRevisions = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> statisticsRequests = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, int> chatRevisions = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> chatRequests = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, int> logRevisions = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> logRequests = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private bool dashboardMode;
        private readonly Dictionary<IntPtr, int> originalStyles = new Dictionary<IntPtr, int>();
        private readonly string botDir = ProfileService.GetBotDirectory();
        private readonly DispatcherTimer statusTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2) };
        private bool polling;
        private bool closing;


        public MainWindow()
        {
            InitializeComponent();
            Activated += (sender, args) => UpdateInputAttachment();
            Deactivated += (sender, args) => DetachInput();
            RefreshProfiles();
            statusTimer.Tick += StatusTimer_Tick;
            statusTimer.Start();
            Message.Text = "Bot folder: " + botDir + "  •  Open an existing profile or type a new name.";
        }

        private void RefreshProfiles() { Profiles.ItemsSource = ProfileService.GetProfiles(botDir); Profiles.Text = "Default"; }
        private void Refresh_Click(object sender, RoutedEventArgs e) => RefreshProfiles();
        private async void OpenProfile_Click(object sender, RoutedEventArgs e)
        {
            var profile = Profiles.Text.Trim();
            if (string.IsNullOrWhiteSpace(profile) || profile.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 || profile == "." || profile == "..") { Message.Text = "Enter a valid profile name."; return; }
            if (processes.TryGetValue(profile, out var existing) && !existing.HasExited) { Message.Text = "This profile is already open in the manager."; return; }
            var exe = Path.Combine(botDir, "OasisBot.exe");
            if (!File.Exists(exe)) { Message.Text = "OasisBot.exe not found. Put the manager in the OasisBot folder."; return; }
            OpenProfileButton.IsEnabled = false;
            try
            {
                var psi = new ProcessStartInfo(exe) { WorkingDirectory = botDir, UseShellExecute = false };
                psi.ArgumentList.Add("-p"); psi.ArgumentList.Add(profile);
                var process = Process.Start(psi);
                if (process == null) throw new InvalidOperationException("Could not start OasisBot.");
                processes[profile] = process;
                var panel = new Forms.Panel { Dock = Forms.DockStyle.Fill, BackColor = System.Drawing.Color.FromArgb(16, 22, 37) };
                var host = new WindowsFormsHost { Child = panel };
                var dashboard = new AccountDashboard(profile) { Visibility = currentPage == "dashboard" ? Visibility.Visible : Visibility.Collapsed };
                host.Visibility = dashboardMode ? Visibility.Collapsed : Visibility.Visible;
                dashboard.CommandRequested += start => SendBotCommand(profile, start);
                var general = new GeneralPage(profile) { Visibility = currentPage == "general" ? Visibility.Visible : Visibility.Collapsed };
                general.OptionRequested += (name, value) => SetGeneralOption(profile, name, value);
                general.NumberRequested += (name, value) => SetGeneralNumber(profile, name, value);
                general.BrowseRequested += () => BrowseGeneralPath(profile);
                general.PathRequested += value => SetGeneralPath(profile, value);
                general.ClientTypeRequested += value => SetGeneralClientType(profile, value);
                general.ActionRequested += action => SetGeneralAction(profile, action);
                general.PendingRequested += () => ToggleGeneralPending(profile);
                general.OriginalRequested += () => SetPage("original");
                generalPages[profile] = general;
                var training = new TrainingPage(profile) { Visibility = currentPage == "training" ? Visibility.Visible : Visibility.Collapsed };
                training.OptionRequested += (name, value) => SetTrainingOption(profile, name, value);
                training.NumberRequested += (name, value) => SetTrainingNumber(profile, name, value);
                training.BrowseRequested += () => BrowseTrainingPath(profile);
                training.PathRequested += value => SetTrainingPath(profile, value);
                training.AreaRequested += (x, y, region, radius) => SetTrainingArea(profile, x, y, region, radius);
                training.ModeRequested += mode => SetTrainingMode(profile, mode);
                training.AvoidanceRequested += (key, behavior) => SetTrainingAvoidance(profile, key, behavior);
                training.ActionRequested += (action, index, name, radius) => SetTrainingAction(profile, action, index, name, radius);
                training.OriginalRequested += () => SetPage("original");
                trainingPages[profile] = training;
                var skills = new SkillsPage(profile) { Visibility = currentPage == "skills" ? Visibility.Visible : Visibility.Collapsed };
                skills.OptionRequested += (name, value) => SetSkillsOption(profile, name, value);
                skills.NumberRequested += (name, value) => SetSkillsNumber(profile, name, value);
                skills.SkillRequested += (name, value) => SetSkillsSkill(profile, name, value);
                skills.AttackListRequested += value => SetSkillsAttackList(profile, value);
                skills.BuffListRequested += value => SetSkillsBuffList(profile, value);
                skills.ActionRequested += (action, skillId, memberId) => SetSkillsAction(profile, action, skillId, memberId);
                skills.IconsRequested += value => LoadSkillIcons(profile, value);
                skills.OriginalRequested += () => SetPage("original");
                skillsPages[profile] = skills;
                var protection = new ProtectionPage(profile) { Visibility = currentPage == "protection" ? Visibility.Visible : Visibility.Collapsed };
                protection.OptionRequested += (name, value) => SetProtectionOption(profile, name, value);
                protection.NumberRequested += (name, value) => SetProtectionNumber(profile, name, value);
                protection.SkillRequested += (name, value) => SetProtectionSkill(profile, name, value);
                protection.ActionRequested += action => SetProtectionAction(profile, action);
                protection.OriginalRequested += () => SetPage("original");
                protectionPages[profile] = protection;
                var party = new PartyPage(profile) { Visibility = currentPage == "party" ? Visibility.Visible : Visibility.Collapsed };
                party.OptionRequested += (name, value) => SetPartyOption(profile, name, value);
                party.NumberRequested += (name, value) => SetPartyNumber(profile, name, value);
                party.TextRequested += (name, value) => SetPartyText(profile, name, value);
                party.ListRequested += (name, value) => SetPartyList(profile, name, value);
                party.BuffRequested += (name, group, value) => SetPartyBuff(profile, name, group, value);
                party.ActionRequested += (action, targetId) => SetPartyAction(profile, action, targetId);
                party.OriginalRequested += () => SetPage("original");
                partyPages[profile] = party;
                var inventory = new InventoryPage(profile) { Visibility = currentPage == "inventory" ? Visibility.Visible : Visibility.Collapsed };
                inventory.OptionRequested += (name, value) => SetInventoryOption(profile, name, value);
                inventory.ListRequested += (name, value) => SetInventoryList(profile, name, value);
                inventory.ActionRequested += (action, container, slot, mapId, fingerprint) => SetInventoryAction(profile, action, container, slot, mapId, fingerprint);
                inventory.IconsRequested += value => LoadSkillIcons(profile, value);
                inventory.OriginalRequested += () => SetPage("original");
                inventoryPages[profile] = inventory;
                var items = new ItemsPage(profile) { Visibility = currentPage == "items" ? Visibility.Visible : Visibility.Collapsed };
                items.OptionRequested += (name, value) => SetItemsOption(profile, name, value);
                items.ListRequested += (name, value) => SetItemsList(profile, name, value);
                items.ShoppingRequested += value => SetItemsShopping(profile, value);
                items.ProductsRequested += (category, search, equipment) => LoadItemsProducts(profile, category, search, equipment);
                items.SearchRequested += filter => SearchItems(profile, filter);
                items.FilterActionRequested += (action, codeName, onlyChar) => SetItemsFilterAction(profile, action, codeName, onlyChar);
                items.RefreshRequested += () => RefreshItemsNow(profile);
                items.IconsRequested += value => LoadSkillIcons(profile, value);
                items.OriginalRequested += () => SetPage("original");
                itemsPages[profile] = items;
                var map = new MapPage(profile) { Visibility = currentPage == "map" ? Visibility.Visible : Visibility.Collapsed };
                map.OptionRequested += (name, value) => SetMapOption(profile, name, value);
                map.ViewTypeRequested += viewType => SetMapView(profile, viewType);
                map.ActionRequested += (action, x, y, frameToken) => SetMapAction(profile, action, x, y, frameToken);
                map.OriginalRequested += () => SetPage("original");
                mapPages[profile] = map;
                var statistics = new StatisticsPage(profile) { Visibility = currentPage == "statistics" ? Visibility.Visible : Visibility.Collapsed };
                statistics.OptionRequested += (name, value) => SetStatisticsOption(profile, name, value);
                statistics.ResetRequested += (action, statisticName) => SetStatisticsAction(profile, action, statisticName);
                statistics.RefreshRequested += () => RefreshStatisticsNow(profile);
                statistics.OriginalRequested += () => SetPage("original");
                statisticsPages[profile] = statistics;
                var chat = new ChatPage(profile) { Visibility = currentPage == "chat" ? Visibility.Visible : Visibility.Collapsed };
                chat.SendRequested += (channel, message, receiver) => SendChatMessage(profile, channel, message, receiver);
                chat.ActionRequested += (action, channel) => SetChatAction(profile, action, channel);
                chat.RefreshRequested += () => RefreshChatNow(profile);
                chat.OriginalRequested += () => SetPage("original");
                chatPages[profile] = chat;
                var log = new LogPage(profile) { Visibility = currentPage == "log" ? Visibility.Visible : Visibility.Collapsed };
                log.OptionRequested += (name, value) => SetLogOption(profile, name, value);
                log.ActionRequested += action => SetLogAction(profile, action);
                log.RefreshRequested += () => RefreshLogNow(profile);
                log.OriginalRequested += () => SetPage("original");
                logPages[profile] = log;
                botHosts[profile] = host;
                dashboards[profile] = dashboard;
                var content = new Grid();
                content.Children.Add(host);
                content.Children.Add(dashboard);
                content.Children.Add(general);
                content.Children.Add(training);
                content.Children.Add(skills);
                content.Children.Add(protection);
                content.Children.Add(party);
                content.Children.Add(inventory);
                content.Children.Add(items);
                content.Children.Add(map);
                content.Children.Add(statistics);
                content.Children.Add(chat);
                content.Children.Add(log);
                var tab = new TabItem { Header = profile, Content = content, Tag = profile };
                Tabs.Items.Add(tab); Tabs.SelectedItem = tab;
                Message.Text = "Starting " + profile + "… wait for OasisBot to finish loading.";
                // The bot can show a splash screen before its main window. Only embed the actual Main form.
                IntPtr hwnd = IntPtr.Zero;
                for (int i = 0; i < 240 && !closing && !process.HasExited; i++)
                {
                    await Task.Delay(500);
                    if (closing) return;
                    process.Refresh();
                    hwnd = FindMainWindow(process.Id);
                    if (hwnd != IntPtr.Zero) break;
                }
                if (hwnd == IntPtr.Zero) { Message.Text = "Could not embed the bot window. Check OasisBot for dialogs or startup errors."; return; }
                var panelHandle = panel.Handle;
                var botDpi = GetWindowDpiAwarenessContext(hwnd);
                var hostDpi = GetWindowDpiAwarenessContext(panelHandle);
                if (botDpi == IntPtr.Zero || hostDpi == IntPtr.Zero || !AreDpiAwarenessContextsEqual(botDpi, hostDpi))
                {
                    Message.Text = "Cannot safely embed: the bot and manager use different Windows DPI settings. The bot remains in its own window.";
                    return;
                }
                int style = GetWindowLong(hwnd, -16);
                Marshal.SetLastPInvokeError(0);
                var previousParent = SetParent(hwnd, panelHandle);
                int parentError = Marshal.GetLastPInvokeError();
                if (previousParent == IntPtr.Zero && parentError != 0)
                {
                    Message.Text = "Could not embed the bot (Windows error " + parentError + "). The bot remains in its own window.";
                    return;
                }
                Marshal.SetLastPInvokeError(0);
                int previousStyle = SetWindowLong(hwnd, -16, (style & ~unchecked((int)0x80C00000)) | 0x40000000);
                int styleError = Marshal.GetLastPInvokeError();
                if (previousStyle == 0 && styleError != 0)
                {
                    SetParent(hwnd, previousParent);
                    SetWindowLong(hwnd, -16, style);
                    ShowWindow(hwnd, 5);
                    Message.Text = "Could not embed the bot (Windows error " + styleError + "). The bot remains in its own window.";
                    return;
                }
                originalStyles[hwnd] = style;
                void ResizeBot() { if (!panel.IsDisposed) MoveWindow(hwnd, 0, 0, panel.ClientSize.Width, panel.ClientSize.Height, true); }
                panel.Resize += (s, args) => ResizeBot();
                ResizeBot(); ShowWindow(hwnd, 5);
                embeddedWindows[profile] = hwnd;
                Message.Text = "Embedded " + profile + ". The original bot controls are inside its tab.";
                UpdateInputAttachment();
            }
            catch (Exception ex) { Message.Text = "Could not start profile: " + ex.Message; }
            finally { OpenProfileButton.IsEnabled = true; }
        }
        private void Tabs_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (e.Source == Tabs && AccountStatus != null)
            {
                AccountStatus.Text = "Checking account status…";
                UpdateInputAttachment();
            }
        }

        // WinFormsHost does not automatically share keyboard focus with a foreign
        // process. Attach only the selected bot's input queue while we are active.
        private void UpdateInputAttachment()
        {
            if (closing || dashboardMode || !IsActive || !(Tabs.SelectedItem is TabItem selected) ||
                !(selected.Tag is string profile) || !embeddedWindows.TryGetValue(profile, out var window))
            {
                DetachInput();
                return;
            }
            uint thread = GetWindowThreadProcessId(window, out _);
            if (thread == attachedBotThread && thread != 0) return;
            DetachInput();
            if (thread == 0) return;
            if (AttachThreadInput(GetCurrentThreadId(), thread, true))
                attachedBotThread = thread;
            else
                Message.Text = "Could not connect keyboard focus to the bot (Windows error " + Marshal.GetLastWin32Error() + ").";
        }

        private void DetachInput()
        {
            if (attachedBotThread == 0) return;
            AttachThreadInput(GetCurrentThreadId(), attachedBotThread, false);
            attachedBotThread = 0;
        }

        private async void StatusTimer_Tick(object sender, EventArgs e)
        {
            if (polling || closing) return;
            if (!(Tabs.SelectedItem is TabItem selected) || !(selected.Tag is string profile) ||
                !processes.TryGetValue(profile, out var process))
            {
                AccountStatus.Text = "No account selected";
                return;
            }
            polling = true;
            try
            {
                if (process.HasExited)
                {
                    AccountStatus.Text = profile + " • Bot process exited";
                    dashboards[profile].SetStatus(null, "Bot process exited");
                    if (currentPage == "general") generalPages[profile].SetSettings(null);
                    if (currentPage == "training") trainingPages[profile].SetSettings(null);
                    if (currentPage == "skills") skillsPages[profile].SetSettings(null);
                    if (currentPage == "protection") protectionPages[profile].SetSettings(null);
                    if (currentPage == "party") partyPages[profile].SetSettings(null);
                    if (currentPage == "inventory") inventoryPages[profile].SetSettings(null);
                    if (currentPage == "items") itemsPages[profile].SetSettings(null);
                    if (currentPage == "map") mapPages[profile].SetSettings(null);
                    if (currentPage == "statistics") statisticsPages[profile].SetSettings(null);
                    if (currentPage == "chat") chatPages[profile].SetSettings(null);
                    if (currentPage == "log") logPages[profile].SetSettings(null);
                    return;
                }
                int port = ProfileService.ReadBridgePort(botDir, profile, process.Id);
                if (port == 0)
                {
                    AccountStatus.Text = profile + " • Waiting for local bridge";
                    dashboards[profile].SetStatus(null, "Waiting for local bridge");
                    if (currentPage == "general") generalPages[profile].SetSettings(null);
                    if (currentPage == "training") trainingPages[profile].SetSettings(null);
                    if (currentPage == "skills") skillsPages[profile].SetSettings(null);
                    if (currentPage == "protection") protectionPages[profile].SetSettings(null);
                    if (currentPage == "party") partyPages[profile].SetSettings(null);
                    if (currentPage == "inventory") inventoryPages[profile].SetSettings(null);
                    if (currentPage == "items") itemsPages[profile].SetSettings(null);
                    if (currentPage == "map") mapPages[profile].SetSettings(null);
                    if (currentPage == "statistics") statisticsPages[profile].SetSettings(null);
                    if (currentPage == "chat") chatPages[profile].SetSettings(null);
                    if (currentPage == "log") logPages[profile].SetSettings(null);
                    return;
                }
                var response = await new BridgeClient(port).GetStatusAsync();
                // Don't display an older tab's response after the user changes tabs.
                if (closing || !ReferenceEquals(Tabs.SelectedItem, selected)) return;
                var status = response?.status;
                if (response?.ok != true || status == null || status.pid != process.Id ||
                    !string.Equals(status.profile, profile, StringComparison.OrdinalIgnoreCase))
                {
                    AccountStatus.Text = profile + " • Bridge unavailable or identity mismatch";
                    dashboards[profile].SetStatus(null, "Bridge unavailable or identity mismatch");
                    if (currentPage == "general") generalPages[profile].SetSettings(null);
                    if (currentPage == "training") trainingPages[profile].SetSettings(null);
                    if (currentPage == "skills") skillsPages[profile].SetSettings(null);
                    if (currentPage == "protection") protectionPages[profile].SetSettings(null);
                    if (currentPage == "party") partyPages[profile].SetSettings(null);
                    if (currentPage == "inventory") inventoryPages[profile].SetSettings(null);
                    if (currentPage == "items") itemsPages[profile].SetSettings(null);
                    if (currentPage == "map") mapPages[profile].SetSettings(null);
                    if (currentPage == "statistics") statisticsPages[profile].SetSettings(null);
                    if (currentPage == "chat") chatPages[profile].SetSettings(null);
                    if (currentPage == "log") logPages[profile].SetSettings(null);
                    return;
                }
                if (status.protocolVersion < BridgeClient.RequiredProtocolVersion)
                {
                    AccountStatus.Text = profile + " • Matching bot update required";
                    dashboards[profile].SetStatus(null, "Matching bot update required");
                    if (currentPage == "general") generalPages[profile].SetSettings(null);
                    if (currentPage == "training") trainingPages[profile].SetSettings(null);
                    if (currentPage == "skills") skillsPages[profile].SetSettings(null);
                    if (currentPage == "protection") protectionPages[profile].SetSettings(null);
                    if (currentPage == "party") partyPages[profile].SetSettings(null);
                    if (currentPage == "inventory") inventoryPages[profile].SetSettings(null);
                    if (currentPage == "items") itemsPages[profile].SetSettings(null);
                    if (currentPage == "map") mapPages[profile].SetSettings(null);
                    if (currentPage == "statistics") statisticsPages[profile].SetSettings(null);
                    if (currentPage == "chat") chatPages[profile].SetSettings(null);
                    if (currentPage == "log") logPages[profile].SetSettings(null);
                    return;
                }
                if (currentPage == "general") await RefreshGeneral(profile, process, port, selected);
                if (closing || !ReferenceEquals(Tabs.SelectedItem, selected)) return;
                if (currentPage == "training") await RefreshTraining(profile, process, port, selected);
                if (closing || !ReferenceEquals(Tabs.SelectedItem, selected)) return;
                if (currentPage == "skills") await RefreshSkills(profile, process, port, selected);
                if (closing || !ReferenceEquals(Tabs.SelectedItem, selected)) return;
                if (currentPage == "protection") await RefreshProtection(profile, process, port, selected);
                if (closing || !ReferenceEquals(Tabs.SelectedItem, selected)) return;
                if (currentPage == "party") await RefreshParty(profile, process, port, selected);
                if (closing || !ReferenceEquals(Tabs.SelectedItem, selected)) return;
                if (currentPage == "inventory") await RefreshInventory(profile, process, port, selected);
                if (closing || !ReferenceEquals(Tabs.SelectedItem, selected)) return;
                if (currentPage == "items") await RefreshItems(profile, process, port, selected);
                if (closing || !ReferenceEquals(Tabs.SelectedItem, selected)) return;
                if (currentPage == "map") await RefreshMap(profile, process, port, selected);
                if (closing || !ReferenceEquals(Tabs.SelectedItem, selected)) return;
                if (currentPage == "statistics") await RefreshStatistics(profile, process, port, selected);
                if (closing || !ReferenceEquals(Tabs.SelectedItem, selected)) return;
                if (currentPage == "log") await RefreshLog(profile, process, port, selected);
                if (closing || !ReferenceEquals(Tabs.SelectedItem, selected)) return;
                if (currentPage == "chat") await RefreshChat(profile, process, port, selected);
                if (closing || !ReferenceEquals(Tabs.SelectedItem, selected)) return;
                dashboards[profile].SetStatus(status, status.online ? "Online • " + (status.server ?? "") : "Offline • waiting for character");
                string character = string.IsNullOrWhiteSpace(status.character) ? "No character" : status.character;
                AccountStatus.Text = $"{profile} • {character} • {(status.online ? "Online" : "Offline")} • " +
                    $"Bot: {(status.botRunning ? "Running" : "Stopped")} • Lv {status.level} • HP {status.hp}/{status.hpMax} • MP {status.mp}/{status.mpMax}";
            }
            catch (Exception)
            {
                if (!closing && ReferenceEquals(Tabs.SelectedItem, selected))
                {
                    AccountStatus.Text = profile + " • Unable to read status";
                    dashboards[profile].SetStatus(null, "Unable to read status");
                    if (currentPage == "general") generalPages[profile].SetSettings(null);
                    if (currentPage == "training") trainingPages[profile].SetSettings(null);
                    if (currentPage == "skills") skillsPages[profile].SetSettings(null);
                    if (currentPage == "protection") protectionPages[profile].SetSettings(null);
                    if (currentPage == "party") partyPages[profile].SetSettings(null);
                    if (currentPage == "inventory") inventoryPages[profile].SetSettings(null);
                    if (currentPage == "items") itemsPages[profile].SetSettings(null);
                    if (currentPage == "map") mapPages[profile].SetSettings(null);
                    if (currentPage == "statistics") statisticsPages[profile].SetSettings(null);
                    if (currentPage == "chat") chatPages[profile].SetSettings(null);
                    if (currentPage == "log") logPages[profile].SetSettings(null);
                }
            }
            finally { polling = false; }
        }

        private void Dashboard_Click(object sender, RoutedEventArgs e) => SetPage("dashboard");
        private void General_Click(object sender, RoutedEventArgs e) => SetPage("general");
        private void Training_Click(object sender, RoutedEventArgs e) => SetPage("training");
        private void Skills_Click(object sender, RoutedEventArgs e) => SetPage("skills");
        private void Protection_Click(object sender, RoutedEventArgs e) => SetPage("protection");
        private void Party_Click(object sender, RoutedEventArgs e) => SetPage("party");
        private void Inventory_Click(object sender, RoutedEventArgs e) => SetPage("inventory");
        private void Items_Click(object sender, RoutedEventArgs e) => SetPage("items");
        private void Map_Click(object sender, RoutedEventArgs e) => SetPage("map");
        private void Statistics_Click(object sender, RoutedEventArgs e) => SetPage("statistics");
        private void Chat_Click(object sender, RoutedEventArgs e) => SetPage("chat");
        private void Log_Click(object sender, RoutedEventArgs e) => SetPage("log");
        private void Original_Click(object sender, RoutedEventArgs e) => SetPage("original");
        private void SetPage(string page)
        {
            currentPage = page;
            dashboardMode = page != "original";
            DashboardButton.Appearance = page == "dashboard" ? Wpf.Ui.Controls.ControlAppearance.Primary : Wpf.Ui.Controls.ControlAppearance.Secondary;
            GeneralButton.Appearance = page == "general" ? Wpf.Ui.Controls.ControlAppearance.Primary : Wpf.Ui.Controls.ControlAppearance.Secondary;
            TrainingButton.Appearance = page == "training" ? Wpf.Ui.Controls.ControlAppearance.Primary : Wpf.Ui.Controls.ControlAppearance.Secondary;
            SkillsButton.Appearance = page == "skills" ? Wpf.Ui.Controls.ControlAppearance.Primary : Wpf.Ui.Controls.ControlAppearance.Secondary;
            ProtectionButton.Appearance = page == "protection" ? Wpf.Ui.Controls.ControlAppearance.Primary : Wpf.Ui.Controls.ControlAppearance.Secondary;
            PartyButton.Appearance = page == "party" ? Wpf.Ui.Controls.ControlAppearance.Primary : Wpf.Ui.Controls.ControlAppearance.Secondary;
            InventoryButton.Appearance = page == "inventory" ? Wpf.Ui.Controls.ControlAppearance.Primary : Wpf.Ui.Controls.ControlAppearance.Secondary;
            ItemsButton.Appearance = page == "items" ? Wpf.Ui.Controls.ControlAppearance.Primary : Wpf.Ui.Controls.ControlAppearance.Secondary;
            MapButton.Appearance = page == "map" ? Wpf.Ui.Controls.ControlAppearance.Primary : Wpf.Ui.Controls.ControlAppearance.Secondary;
            StatisticsButton.Appearance = page == "statistics" ? Wpf.Ui.Controls.ControlAppearance.Primary : Wpf.Ui.Controls.ControlAppearance.Secondary;
            ChatButton.Appearance = page == "chat" ? Wpf.Ui.Controls.ControlAppearance.Primary : Wpf.Ui.Controls.ControlAppearance.Secondary;
            LogButton.Appearance = page == "log" ? Wpf.Ui.Controls.ControlAppearance.Primary : Wpf.Ui.Controls.ControlAppearance.Secondary;
            OriginalButton.Appearance = page == "original" ? Wpf.Ui.Controls.ControlAppearance.Primary : Wpf.Ui.Controls.ControlAppearance.Secondary;
            DetachInput();
            foreach (var item in botHosts) item.Value.Visibility = page == "original" ? Visibility.Visible : Visibility.Collapsed;
            foreach (var item in dashboards) item.Value.Visibility = page == "dashboard" ? Visibility.Visible : Visibility.Collapsed;
            foreach (var item in generalPages) item.Value.Visibility = page == "general" ? Visibility.Visible : Visibility.Collapsed;
            foreach (var item in trainingPages) item.Value.Visibility = page == "training" ? Visibility.Visible : Visibility.Collapsed;
            foreach (var item in skillsPages) item.Value.Visibility = page == "skills" ? Visibility.Visible : Visibility.Collapsed;
            foreach (var item in protectionPages) item.Value.Visibility = page == "protection" ? Visibility.Visible : Visibility.Collapsed;
            foreach (var item in partyPages) item.Value.Visibility = page == "party" ? Visibility.Visible : Visibility.Collapsed;
            foreach (var item in inventoryPages) item.Value.Visibility = page == "inventory" ? Visibility.Visible : Visibility.Collapsed;
            foreach (var item in itemsPages) item.Value.Visibility = page == "items" ? Visibility.Visible : Visibility.Collapsed;
            foreach (var item in mapPages) item.Value.Visibility = page == "map" ? Visibility.Visible : Visibility.Collapsed;
            foreach (var item in statisticsPages) item.Value.Visibility = page == "statistics" ? Visibility.Visible : Visibility.Collapsed;
            foreach (var item in chatPages) item.Value.Visibility = page == "chat" ? Visibility.Visible : Visibility.Collapsed;
            foreach (var item in logPages) item.Value.Visibility = page == "log" ? Visibility.Visible : Visibility.Collapsed;
            UpdateInputAttachment();
        }

        private async Task RefreshGeneral(string profile, Process process, int port, TabItem selected)
        {
            var page = generalPages[profile];
            if (generalRequests.Contains(profile)) return;
            generalRevisions.TryGetValue(profile, out var revision);
            var reply = await new BridgeClient(port).GetGeneralAsync(profile, process.Id);
            generalRevisions.TryGetValue(profile, out var currentRevision);
            if (closing || currentPage != "general" || generalRequests.Contains(profile) || revision != currentRevision || !ReferenceEquals(Tabs.SelectedItem, selected)) return;
            if (reply?.ok != true || reply.general == null || reply.status?.pid != process.Id ||
                !string.Equals(reply.status?.profile, profile, StringComparison.OrdinalIgnoreCase))
            {
                page.SetSettings(null);
                page.SetResult("General bridge unavailable. Install the matching full bot update.", true);
                return;
            }
            if (reply.status.protocolVersion < BridgeClient.RequiredProtocolVersion)
            {
                page.SetSettings(null);
                page.SetResult("This Manager requires bridge protocol v12. Install the matching full bot update.", true);
                return;
            }
            page.SetClientTypes(reply.clientTypes);
            page.SetSettings(reply.general);
        }

        private async void SetGeneralOption(string profile, string name, bool value)
        {
            int pid = GetProcessId(profile);
            if (pid == 0) return;
            await ExecuteGeneralRequest(profile,
                port => new BridgeClient(port).SetGeneralAsync(profile, pid, name, value),
                "Saved for " + profile + ".");
        }

        private async void SetGeneralNumber(string profile, string name, decimal value)
        {
            int pid = GetProcessId(profile);
            if (pid == 0) return;
            await ExecuteGeneralRequest(profile,
                port => new BridgeClient(port).SetGeneralNumberAsync(profile, pid, name, value),
                "Saved for " + profile + ".");
        }

        private void BrowseGeneralPath(string profile)
        {
            var dialog = new Microsoft.Win32.OpenFileDialog
            {
                Title = "Choose the Silkroad client executable",
                Filter = "Silkroad client (*.exe)|*.exe|All files (*.*)|*.*",
                FileName = "sro_client.exe",
                CheckFileExists = true
            };
            if (dialog.ShowDialog() == true)
                SetGeneralPath(profile, dialog.FileName);
        }

        private async void SetGeneralPath(string profile, string path)
        {
            int pid = GetProcessId(profile);
            if (pid == 0) return;
            await ExecuteGeneralRequest(profile,
                port => new BridgeClient(port).SetGeneralPathAsync(profile, pid, path),
                "Path saved for " + profile + ". Restart the bot if it does not detect the change.");
        }

        private async void SetGeneralClientType(string profile, int clientType)
        {
            int pid = GetProcessId(profile);
            if (pid == 0) return;
            await ExecuteGeneralRequest(profile,
                port => new BridgeClient(port).SetClientTypeAsync(profile, pid, clientType),
                "Client version saved for " + profile + ".");
        }

        private async void SetGeneralAction(string profile, string action)
        {
            int pid = GetProcessId(profile);
            if (pid == 0) return;
            if (action == "killClient" || action == "disconnect" || action == "goClientless")
            {
                string warning = action switch
                {
                    "killClient" => "Close the game client for this profile? The bot may switch to clientless if Stay connected is enabled.",
                    "disconnect" => "Disconnect this profile from clientless mode?",
                    _ => "Close the game client and continue this profile in clientless mode?"
                };
                var answer = MessageBox.Show(warning, "Confirm client action", MessageBoxButton.YesNo, MessageBoxImage.Warning);
                if (answer != MessageBoxResult.Yes) return;
            }

            await ExecuteGeneralRequest(profile,
                port => new BridgeClient(port).GeneralActionAsync(profile, pid, action),
                "Request sent to " + profile + ". Waiting for the client state to update…");
        }

        private async void ToggleGeneralPending(string profile)
        {
            int pid = GetProcessId(profile);
            if (pid == 0) return;
            await ExecuteGeneralRequest(profile,
                port => new BridgeClient(port).TogglePendingAsync(profile, pid),
                "Pending window request sent to " + profile + ".");
        }

        private int GetProcessId(string profile)
        {
            return processes.TryGetValue(profile, out var process) && !process.HasExited ? process.Id : 0;
        }

        private async Task ExecuteGeneralRequest(string profile, Func<int, Task<BridgeResponse>> request, string successMessage)
        {
            if (!generalPages.TryGetValue(profile, out var page) || !processes.TryGetValue(profile, out var process))
                return;

            if (!generalRequests.Add(profile)) return;
            generalRevisions.TryGetValue(profile, out var revision);
            generalRevisions[profile] = revision + 1;
            page.SetBusy(true);
            try
            {
                if (process.HasExited)
                {
                    page.SetSettings(null);
                    page.SetResult("Bot process exited.", true);
                    return;
                }

                int port = ProfileService.ReadBridgePort(botDir, profile, process.Id);
                if (port == 0)
                {
                    page.SetSettings(null);
                    page.SetResult("Bridge unavailable for " + profile + ".", true);
                    return;
                }

                var result = await request(port);
                if (result?.ok != true || result.general == null || result.status == null)
                {
                    page.SetResult("Could not complete the request: " + (result?.error ?? "no response"), true);
                    return;
                }
                if (result.status.pid != process.Id ||
                    !string.Equals(result.status.profile, profile, StringComparison.OrdinalIgnoreCase))
                {
                    page.SetSettings(null);
                    page.SetResult("Response identity mismatch. The result is unknown; check the original bot window.", true);
                    return;
                }
                if (result.status.protocolVersion < BridgeClient.RequiredProtocolVersion)
                {
                    page.SetSettings(null);
                    page.SetResult("This Manager requires bridge protocol v12. Install the matching full bot update.", true);
                    return;
                }

                page.SetBusy(false);
                page.SetClientTypes(result.clientTypes);
                page.SetSettings(result.general);
                page.SetResult(successMessage);
            }
            catch (Exception ex)
            {
                page.SetResult("Could not complete the request: " + ex.Message, true);
            }
            finally
            {
                generalRequests.Remove(profile);
                page.SetBusy(false);
            }
        }

        private async Task RefreshTraining(string profile, Process process, int port, TabItem selected)
        {
            var page = trainingPages[profile];
            if (trainingRequests.Contains(profile)) return;
            trainingRevisions.TryGetValue(profile, out var revision);
            var reply = await new BridgeClient(port).GetTrainingAsync(profile, process.Id);
            trainingRevisions.TryGetValue(profile, out var currentRevision);
            if (closing || currentPage != "training" || trainingRequests.Contains(profile) || revision != currentRevision || !ReferenceEquals(Tabs.SelectedItem, selected)) return;
            if (reply?.ok != true || reply.training == null || reply.status?.pid != process.Id ||
                !string.Equals(reply.status?.profile, profile, StringComparison.OrdinalIgnoreCase))
            {
                page.SetSettings(null);
                page.SetResult("Training bridge unavailable. Install the matching full bot update.", true);
                return;
            }
            if (reply.status.protocolVersion < BridgeClient.RequiredProtocolVersion)
            {
                page.SetSettings(null);
                page.SetResult("This Manager requires bridge protocol v12. Install the matching full bot update.", true);
                return;
            }
            page.SetSettings(reply.training);
        }

        private async void SetTrainingOption(string profile, string name, bool value)
        {
            int pid = GetProcessId(profile);
            if (pid == 0) return;
            await ExecuteTrainingRequest(profile,
                port => new BridgeClient(port).SetTrainingAsync(profile, pid, name, value),
                "Saved for " + profile + ".");
        }

        private async void SetTrainingNumber(string profile, string name, decimal value)
        {
            int pid = GetProcessId(profile);
            if (pid == 0) return;
            await ExecuteTrainingRequest(profile,
                port => new BridgeClient(port).SetTrainingNumberAsync(profile, pid, name, value),
                "Saved for " + profile + ".");
        }

        private void BrowseTrainingPath(string profile)
        {
            var dialog = new Microsoft.Win32.OpenFileDialog
            {
                Title = "Choose a Training walkback script",
                Filter = "RSBot bot script (*.rbs)|*.rbs|All files (*.*)|*.*",
                CheckFileExists = true
            };
            if (dialog.ShowDialog() == true)
                SetTrainingPath(profile, dialog.FileName);
        }

        private async void SetTrainingPath(string profile, string path)
        {
            int pid = GetProcessId(profile);
            if (pid == 0) return;
            await ExecuteTrainingRequest(profile,
                port => new BridgeClient(port).SetTrainingPathAsync(profile, pid, path),
                "Walkback script saved for " + profile + ".");
        }

        private async void SetTrainingArea(string profile, float x, float y, int region, int radius)
        {
            int pid = GetProcessId(profile);
            if (pid == 0) return;
            await ExecuteTrainingRequest(profile,
                port => new BridgeClient(port).SetTrainingAreaAsync(profile, pid, x, y, region, radius),
                "Training area saved for " + profile + ".");
        }

        private async void SetTrainingMode(string profile, string mode)
        {
            int pid = GetProcessId(profile);
            if (pid == 0) return;
            await ExecuteTrainingRequest(profile,
                port => new BridgeClient(port).SetTrainingModeAsync(profile, pid, mode),
                "Movement mode saved for " + profile + ".");
        }

        private async void SetTrainingAvoidance(string profile, string key, string behavior)
        {
            int pid = GetProcessId(profile);
            if (pid == 0) return;
            await ExecuteTrainingRequest(profile,
                port => new BridgeClient(port).SetTrainingAvoidanceAsync(profile, pid, key, behavior),
                "Monster behavior saved for " + profile + ".");
        }

        private async void SetTrainingAction(string profile, string action, int? areaIndex, string message, int? radius)
        {
            int pid = GetProcessId(profile);
            if (pid == 0) return;
            if (action == "removeArea")
            {
                var answer = MessageBox.Show("Remove this training area from the selected profile?", "Confirm area removal", MessageBoxButton.YesNo, MessageBoxImage.Warning);
                if (answer != MessageBoxResult.Yes) return;
            }

            string success = action switch
            {
                "useCurrentPosition" => "Current position saved for " + profile + ".",
                "addCurrentArea" => "Training area added for " + profile + ".",
                "selectArea" => "Active training area changed for " + profile + ".",
                "removeArea" => "Training area removed for " + profile + ".",
                "recordScript" => "Script recorder requested for " + profile + ".",
                "clearWalkback" => "Walkback script cleared for " + profile + ".",
                "updateNavLink" => "NavLink update started. Refresh in a few seconds.",
                _ => "Request sent to " + profile + "."
            };
            await ExecuteTrainingRequest(profile,
                port => new BridgeClient(port).TrainingActionAsync(profile, pid, action, areaIndex, message, radius: radius),
                success);
        }

        private async Task ExecuteTrainingRequest(string profile, Func<int, Task<BridgeResponse>> request, string successMessage)
        {
            if (!trainingPages.TryGetValue(profile, out var page) || !processes.TryGetValue(profile, out var process))
                return;

            if (!trainingRequests.Add(profile)) return;
            trainingRevisions.TryGetValue(profile, out var revision);
            trainingRevisions[profile] = revision + 1;
            page.SetBusy(true);
            try
            {
                if (process.HasExited)
                {
                    page.SetSettings(null);
                    page.SetResult("Bot process exited.", true);
                    return;
                }

                int port = ProfileService.ReadBridgePort(botDir, profile, process.Id);
                if (port == 0)
                {
                    page.SetSettings(null);
                    page.SetResult("Bridge unavailable for " + profile + ".", true);
                    return;
                }

                var result = await request(port);
                if (result?.ok != true || result.training == null || result.status == null)
                {
                    page.SetResult("Could not complete the request: " + (result?.error ?? "no response"), true);
                    return;
                }
                if (result.status.pid != process.Id ||
                    !string.Equals(result.status.profile, profile, StringComparison.OrdinalIgnoreCase))
                {
                    page.SetSettings(null);
                    page.SetResult("Response identity mismatch. The result is unknown; check the original bot window.", true);
                    return;
                }
                if (result.status.protocolVersion < BridgeClient.RequiredProtocolVersion)
                {
                    page.SetSettings(null);
                    page.SetResult("This Manager requires bridge protocol v12. Install the matching full bot update.", true);
                    return;
                }

                page.SetBusy(false);
                page.SetSettings(result.training);
                page.SetResult(successMessage);
            }
            catch (Exception ex)
            {
                page.SetResult("Could not complete the request: " + ex.Message, true);
            }
            finally
            {
                trainingRequests.Remove(profile);
                page.SetBusy(false);
            }
        }

        private async Task RefreshSkills(string profile, Process process, int port, TabItem selected)
        {
            var page = skillsPages[profile];
            if (skillsRequests.Contains(profile)) return;
            skillsRevisions.TryGetValue(profile, out var revision);
            var reply = await new BridgeClient(port).GetSkillsAsync(profile, process.Id);
            skillsRevisions.TryGetValue(profile, out var currentRevision);
            if (closing || currentPage != "skills" || skillsRequests.Contains(profile) || revision != currentRevision || !ReferenceEquals(Tabs.SelectedItem, selected)) return;
            if (reply?.ok != true || reply.skills == null || reply.status?.pid != process.Id ||
                !string.Equals(reply.status?.profile, profile, StringComparison.OrdinalIgnoreCase))
            {
                page.SetSettings(null);
                page.SetResult("Skills bridge unavailable. Install the matching full bot update.", true);
                return;
            }
            if (reply.status.protocolVersion < BridgeClient.RequiredProtocolVersion)
            {
                page.SetSettings(null);
                page.SetResult("This Manager requires bridge protocol v12. Install the matching full bot update.", true);
                return;
            }
            page.SetSettings(reply.skills);
        }

        private async void LoadSkillIcons(string profile, string[] iconKeys)
        {
            if (iconKeys == null || iconKeys.Length == 0 || !skillIconRequests.Add(profile))
                return;
            try
            {
                if (!processes.TryGetValue(profile, out var process) || process.HasExited)
                    return;
                int port = ProfileService.ReadBridgePort(botDir, profile, process.Id);
                if (port == 0)
                    return;
                var reply = await new BridgeClient(port).GetSkillIconsAsync(profile, process.Id, iconKeys);
                if (reply?.ok != true || reply.status?.pid != process.Id ||
                    !string.Equals(reply.status?.profile, profile, StringComparison.OrdinalIgnoreCase))
                    return;
                if (reply.status.protocolVersion < BridgeClient.RequiredProtocolVersion)
                    return;
                skillsPages[profile].SetIcons(reply.skillIcons);
                if (inventoryPages.TryGetValue(profile, out var inventoryPage))
                    inventoryPage.SetIcons(reply.skillIcons);
                if (itemsPages.TryGetValue(profile, out var itemsPage))
                    itemsPage.SetIcons(reply.skillIcons);
            }
            catch
            {
                // Icons are optional; the page keeps a visible placeholder and retries on the next refresh.
            }
            finally
            {
                skillIconRequests.Remove(profile);
            }
        }

        private async void SetSkillsOption(string profile, string name, bool value)
        {
            int pid = GetProcessId(profile);
            if (pid == 0) return;
            await ExecuteSkillsRequest(profile,
                port => new BridgeClient(port).SetSkillsAsync(profile, pid, name, value),
                "Saved for " + profile + ".");
        }

        private async void SetSkillsNumber(string profile, string name, decimal value)
        {
            int pid = GetProcessId(profile);
            if (pid == 0) return;
            await ExecuteSkillsRequest(profile,
                port => new BridgeClient(port).SetSkillsNumberAsync(profile, pid, name, value),
                "Saved for " + profile + ".");
        }

        private async void SetSkillsSkill(string profile, string name, uint skillId)
        {
            int pid = GetProcessId(profile);
            if (pid == 0) return;
            await ExecuteSkillsRequest(profile,
                port => new BridgeClient(port).SetSkillsSkillAsync(profile, pid, name, skillId),
                "Skill selection saved for " + profile + ".");
        }

        private async void SetSkillsAttackList(string profile, uint[] skillIds)
        {
            int pid = GetProcessId(profile);
            if (pid == 0 || !skillsPages.TryGetValue(profile, out var page)) return;
            await ExecuteSkillsRequest(profile,
                port => new BridgeClient(port).SetSkillsListAsync(profile, pid, "attack", page.CurrentAttackRarityIndex, skillIds),
                "Attack list saved for " + profile + ".");
        }

        private async void SetSkillsBuffList(string profile, uint[] skillIds)
        {
            int pid = GetProcessId(profile);
            if (pid == 0) return;
            await ExecuteSkillsRequest(profile,
                port => new BridgeClient(port).SetSkillsListAsync(profile, pid, "buff", 0, skillIds),
                "Buff list saved for " + profile + ".");
        }

        private async void SetSkillsAction(string profile, string action, uint skillId, uint? memberId)
        {
            int pid = GetProcessId(profile);
            if (pid == 0) return;
            string success = action == "refresh"
                ? "Skills refreshed for " + profile + "."
                : "Skill request sent to " + profile + ".";
            await ExecuteSkillsRequest(profile,
                port => new BridgeClient(port).SkillsActionAsync(profile, pid, action, skillId, memberId),
                success);
        }

        private async Task ExecuteSkillsRequest(string profile, Func<int, Task<BridgeResponse>> request, string successMessage)
        {
            if (!skillsPages.TryGetValue(profile, out var page) || !processes.TryGetValue(profile, out var process))
                return;

            if (!skillsRequests.Add(profile)) return;
            skillsRevisions.TryGetValue(profile, out var revision);
            skillsRevisions[profile] = revision + 1;
            page.SetBusy(true);
            try
            {
                if (process.HasExited)
                {
                    page.SetSettings(null);
                    page.SetResult("Bot process exited.", true);
                    return;
                }

                int port = ProfileService.ReadBridgePort(botDir, profile, process.Id);
                if (port == 0)
                {
                    page.SetSettings(null);
                    page.SetResult("Bridge unavailable for " + profile + ".", true);
                    return;
                }

                var result = await request(port);
                if (result?.ok != true || result.skills == null || result.status == null)
                {
                    page.SetResult("Could not complete the request: " + (result?.error ?? "no response"), true);
                    return;
                }
                if (result.status.pid != process.Id ||
                    !string.Equals(result.status.profile, profile, StringComparison.OrdinalIgnoreCase))
                {
                    page.SetSettings(null);
                    page.SetResult("Response identity mismatch. The result is unknown; check the original bot window.", true);
                    return;
                }
                if (result.status.protocolVersion < BridgeClient.RequiredProtocolVersion)
                {
                    page.SetSettings(null);
                    page.SetResult("This Manager requires bridge protocol v12. Install the matching full bot update.", true);
                    return;
                }

                page.SetBusy(false);
                page.SetSettings(result.skills);
                page.SetResult(successMessage);
            }
            catch (Exception ex)
            {
                page.SetResult("Could not complete the request: " + ex.Message, true);
            }
            finally
            {
                skillsRequests.Remove(profile);
                page.SetBusy(false);
            }
        }

        private async Task RefreshProtection(string profile, Process process, int port, TabItem selected)
        {
            var page = protectionPages[profile];
            if (protectionRequests.Contains(profile)) return;
            protectionRevisions.TryGetValue(profile, out var revision);
            var reply = await new BridgeClient(port).GetProtectionAsync(profile, process.Id);
            protectionRevisions.TryGetValue(profile, out var currentRevision);
            if (closing || currentPage != "protection" || protectionRequests.Contains(profile) || revision != currentRevision || !ReferenceEquals(Tabs.SelectedItem, selected)) return;
            if (reply?.ok != true || reply.protection == null || reply.status?.pid != process.Id ||
                !string.Equals(reply.status?.profile, profile, StringComparison.OrdinalIgnoreCase))
            {
                page.SetSettings(null);
                page.SetResult("Protection bridge unavailable. Install the matching full bot update.", true);
                return;
            }
            if (reply.status.protocolVersion < BridgeClient.RequiredProtocolVersion)
            {
                page.SetSettings(null);
                page.SetResult("This Manager requires bridge protocol v12. Install the matching full bot update.", true);
                return;
            }
            page.SetSettings(reply.protection);
        }

        private async void SetProtectionOption(string profile, string name, bool value)
        {
            int pid = GetProcessId(profile);
            if (pid == 0) return;
            await ExecuteProtectionRequest(profile,
                port => new BridgeClient(port).SetProtectionAsync(profile, pid, name, value),
                "Saved for " + profile + ".");
        }

        private async void SetProtectionNumber(string profile, string name, decimal value)
        {
            int pid = GetProcessId(profile);
            if (pid == 0) return;
            await ExecuteProtectionRequest(profile,
                port => new BridgeClient(port).SetProtectionNumberAsync(profile, pid, name, value),
                "Saved for " + profile + ".");
        }

        private async void SetProtectionSkill(string profile, string name, uint skillId)
        {
            int pid = GetProcessId(profile);
            if (pid == 0) return;
            await ExecuteProtectionRequest(profile,
                port => new BridgeClient(port).SetProtectionSkillAsync(profile, pid, name, skillId),
                "Protection skill saved for " + profile + ".");
        }

        private async void SetProtectionAction(string profile, string action)
        {
            int pid = GetProcessId(profile);
            if (pid == 0) return;
            string success = action switch
            {
                "refresh" => "Protection refreshed for " + profile + ".",
                "increaseStats" => "Stat increase started for " + profile + ".",
                "cancelStats" => "Stat increase cancellation requested for " + profile + ".",
                _ => "Protection action sent to " + profile + "."
            };
            await ExecuteProtectionRequest(profile,
                port => new BridgeClient(port).ProtectionActionAsync(profile, pid, action),
                success);
        }

        private async Task ExecuteProtectionRequest(string profile, Func<int, Task<BridgeResponse>> request, string successMessage)
        {
            if (!protectionPages.TryGetValue(profile, out var page) || !processes.TryGetValue(profile, out var process))
                return;

            if (!protectionRequests.Add(profile)) return;
            protectionRevisions.TryGetValue(profile, out var revision);
            protectionRevisions[profile] = revision + 1;
            page.SetBusy(true);
            try
            {
                if (process.HasExited)
                {
                    page.SetSettings(null);
                    page.SetResult("Bot process exited.", true);
                    return;
                }

                int port = ProfileService.ReadBridgePort(botDir, profile, process.Id);
                if (port == 0)
                {
                    page.SetSettings(null);
                    page.SetResult("Bridge unavailable for " + profile + ".", true);
                    return;
                }

                var result = await request(port);
                if (result?.ok != true || result.protection == null || result.status == null)
                {
                    page.SetResult("Could not complete the request: " + (result?.error ?? "no response"), true);
                    return;
                }
                if (result.status.pid != process.Id ||
                    !string.Equals(result.status.profile, profile, StringComparison.OrdinalIgnoreCase))
                {
                    page.SetSettings(null);
                    page.SetResult("Response identity mismatch. The result is unknown; check the original bot window.", true);
                    return;
                }
                if (result.status.protocolVersion < BridgeClient.RequiredProtocolVersion)
                {
                    page.SetSettings(null);
                    page.SetResult("This Manager requires bridge protocol v12. Install the matching full bot update.", true);
                    return;
                }

                page.SetBusy(false);
                page.SetSettings(result.protection);
                page.SetResult(successMessage);
            }
            catch (Exception ex)
            {
                page.SetResult("Could not complete the request: " + ex.Message, true);
            }
            finally
            {
                protectionRequests.Remove(profile);
                page.SetBusy(false);
            }
        }

        private async Task RefreshParty(string profile, Process process, int port, TabItem selected)
        {
            var page = partyPages[profile];
            if (partyRequests.Contains(profile)) return;
            partyRevisions.TryGetValue(profile, out var revision);
            var reply = await new BridgeClient(port).GetPartyAsync(profile, process.Id);
            partyRevisions.TryGetValue(profile, out var currentRevision);
            if (closing || currentPage != "party" || partyRequests.Contains(profile) || revision != currentRevision || !ReferenceEquals(Tabs.SelectedItem, selected)) return;
            if (reply?.ok != true || reply.party == null || reply.status?.pid != process.Id ||
                !string.Equals(reply.status?.profile, profile, StringComparison.OrdinalIgnoreCase))
            {
                page.SetSettings(null);
                page.SetResult("Party bridge unavailable. Install the matching full bot update.", true);
                return;
            }
            if (reply.status.protocolVersion < BridgeClient.RequiredProtocolVersion)
            {
                page.SetSettings(null);
                page.SetResult("This Manager requires bridge protocol v12. Install the matching full bot update.", true);
                return;
            }
            page.SetSettings(reply.party);
        }

        private async void SetPartyOption(string profile, string name, bool value)
        {
            int pid = GetProcessId(profile);
            if (pid == 0) return;
            await ExecutePartyRequest(profile,
                port => new BridgeClient(port).SetPartyAsync(profile, pid, name, value),
                "Saved for " + profile + ".");
        }

        private async void SetPartyNumber(string profile, string name, decimal value)
        {
            int pid = GetProcessId(profile);
            if (pid == 0) return;
            await ExecutePartyRequest(profile,
                port => new BridgeClient(port).SetPartyNumberAsync(profile, pid, name, value),
                "Saved for " + profile + ".");
        }

        private async void SetPartyText(string profile, string name, string value)
        {
            int pid = GetProcessId(profile);
            if (pid == 0) return;
            await ExecutePartyRequest(profile,
                port => new BridgeClient(port).SetPartyTextAsync(profile, pid, name, value),
                "Saved for " + profile + ".");
        }

        private async void SetPartyList(string profile, string name, string[] values)
        {
            int pid = GetProcessId(profile);
            if (pid == 0) return;
            await ExecutePartyRequest(profile,
                port => new BridgeClient(port).SetPartyListAsync(profile, pid, name, values),
                "List saved for " + profile + ".");
        }

        private async void SetPartyBuff(string profile, string name, string group, uint[] skillIds)
        {
            int pid = GetProcessId(profile);
            if (pid == 0) return;
            string success = skillIds == null ? "Buffing member removed for " + profile + "." : "Buffing member saved for " + profile + ".";
            await ExecutePartyRequest(profile,
                port => new BridgeClient(port).SetPartyBuffAsync(profile, pid, name, group, skillIds),
                success);
        }

        private async void SetPartyAction(string profile, string action, uint targetId)
        {
            int pid = GetProcessId(profile);
            if (pid == 0) return;
            string success = action switch
            {
                "refresh" => "Party refreshed for " + profile + ".",
                "refreshMatching" => "Party matching refresh started for " + profile + ".",
                "leave" => "Party leave request sent for " + profile + ".",
                "banish" => "Banish request sent for " + profile + ".",
                "createMatching" => "Party matching entry created for " + profile + ".",
                "changeMatching" => "Party matching entry changed for " + profile + ".",
                "deleteMatching" => "Party matching entry deletion requested for " + profile + ".",
                "joinMatching" => "Party matching join request sent for " + profile + ".",
                _ => "Party action sent to " + profile + "."
            };
            await ExecutePartyRequest(profile,
                port => new BridgeClient(port).PartyActionAsync(profile, pid, action, targetId),
                success);
        }

        private async Task ExecutePartyRequest(string profile, Func<int, Task<BridgeResponse>> request, string successMessage)
        {
            if (!partyPages.TryGetValue(profile, out var page) || !processes.TryGetValue(profile, out var process))
                return;

            if (!partyRequests.Add(profile)) return;
            partyRevisions.TryGetValue(profile, out var revision);
            partyRevisions[profile] = revision + 1;
            page.SetBusy(true);
            try
            {
                if (process.HasExited)
                {
                    page.SetSettings(null);
                    page.SetResult("Bot process exited.", true);
                    return;
                }

                int port = ProfileService.ReadBridgePort(botDir, profile, process.Id);
                if (port == 0)
                {
                    page.SetSettings(null);
                    page.SetResult("Bridge unavailable for " + profile + ".", true);
                    return;
                }

                var result = await request(port);
                if (result?.ok != true || result.party == null || result.status == null)
                {
                    page.SetResult("Could not complete the request: " + (result?.error ?? "no response"), true);
                    return;
                }
                if (result.status.pid != process.Id ||
                    !string.Equals(result.status.profile, profile, StringComparison.OrdinalIgnoreCase))
                {
                    page.SetSettings(null);
                    page.SetResult("Response identity mismatch. The result is unknown; check the original bot window.", true);
                    return;
                }
                if (result.status.protocolVersion < BridgeClient.RequiredProtocolVersion)
                {
                    page.SetSettings(null);
                    page.SetResult("This Manager requires bridge protocol v12. Install the matching full bot update.", true);
                    return;
                }

                page.SetBusy(false);
                page.SetSettings(result.party);
                page.SetResult(successMessage);
            }
            catch (Exception ex)
            {
                page.SetResult("Could not complete the request: " + ex.Message, true);
            }
            finally
            {
                partyRequests.Remove(profile);
                page.SetBusy(false);
            }
        }

        private async Task RefreshInventory(string profile, Process process, int port, TabItem selected)
        {
            var page = inventoryPages[profile];
            if (inventoryRequests.Contains(profile)) return;
            inventoryRevisions.TryGetValue(profile, out var revision);
            var reply = await new BridgeClient(port).GetInventoryAsync(profile, process.Id, page.CurrentContainer);
            inventoryRevisions.TryGetValue(profile, out var currentRevision);
            if (closing || currentPage != "inventory" || inventoryRequests.Contains(profile) || revision != currentRevision || !ReferenceEquals(Tabs.SelectedItem, selected)) return;
            if (reply?.ok != true || reply.inventory == null || reply.status?.pid != process.Id ||
                !string.Equals(reply.status?.profile, profile, StringComparison.OrdinalIgnoreCase))
            {
                page.SetSettings(null);
                page.SetResult("Inventory bridge unavailable. Install the matching full bot update.", true);
                return;
            }
            if (reply.status.protocolVersion < BridgeClient.RequiredProtocolVersion)
            {
                page.SetSettings(null);
                page.SetResult("This Manager requires bridge protocol v12. Install the matching full bot update.", true);
                return;
            }
            page.SetSettings(reply.inventory);
        }

        private async void SetInventoryOption(string profile, string name, bool value)
        {
            int pid = GetProcessId(profile);
            if (pid == 0) return;
            await ExecuteInventoryRequest(profile,
                port => new BridgeClient(port).SetInventoryAsync(profile, pid, name, value, inventoryPages[profile].CurrentContainer),
                "Saved for " + profile + ".");
        }

        private async void SetInventoryList(string profile, string name, string[] values)
        {
            int pid = GetProcessId(profile);
            if (pid == 0) return;
            await ExecuteInventoryRequest(profile,
                port => new BridgeClient(port).SetInventoryListAsync(profile, pid, name, values, inventoryPages[profile].CurrentContainer),
                "Automatic-use list saved for " + profile + ".");
        }

        private async void SetInventoryAction(string profile, string action, int container, int slot, int mapId, string fingerprint)
        {
            int pid = GetProcessId(profile);
            if (pid == 0) return;
            string success = action switch
            {
                "refresh" => "Inventory refreshed for " + profile + ".",
                "sort" => "Inventory sort requested for " + profile + ".",
                "use" or "useRecall" or "useDeath" or "useMap" => "Item-use request sent to " + profile + ".",
                "drop" => "Item-drop request sent to " + profile + ".",
                "moveToPet" => "Move-to-grab-pet request sent to " + profile + ".",
                "moveToPlayer" => "Move-to-character request sent to " + profile + ".",
                "toggleTrainingItem" or "togglePurposeItem" => "Automatic-use list saved for " + profile + ".",
                _ => "Inventory action sent to " + profile + "."
            };
            await ExecuteInventoryRequest(profile,
                port => new BridgeClient(port).InventoryActionAsync(profile, pid, action, container, slot, mapId, fingerprint),
                success);
        }

        private async Task ExecuteInventoryRequest(string profile, Func<int, Task<BridgeResponse>> request, string successMessage)
        {
            if (!inventoryPages.TryGetValue(profile, out var page) || !processes.TryGetValue(profile, out var process))
                return;

            if (!inventoryRequests.Add(profile)) return;
            inventoryRevisions.TryGetValue(profile, out var revision);
            inventoryRevisions[profile] = revision + 1;
            page.SetBusy(true);
            try
            {
                if (process.HasExited)
                {
                    page.SetSettings(null);
                    page.SetResult("Bot process exited.", true);
                    return;
                }

                int port = ProfileService.ReadBridgePort(botDir, profile, process.Id);
                if (port == 0)
                {
                    page.SetSettings(null);
                    page.SetResult("Bridge unavailable for " + profile + ".", true);
                    return;
                }

                var result = await request(port);
                if (result?.ok != true || result.inventory == null || result.status == null)
                {
                    page.SetResult("Could not complete the request: " + (result?.error ?? "no response"), true);
                    return;
                }
                if (result.status.pid != process.Id ||
                    !string.Equals(result.status.profile, profile, StringComparison.OrdinalIgnoreCase))
                {
                    page.SetSettings(null);
                    page.SetResult("Response identity mismatch. The result is unknown; check the original bot window.", true);
                    return;
                }
                if (result.status.protocolVersion < BridgeClient.RequiredProtocolVersion)
                {
                    page.SetSettings(null);
                    page.SetResult("This Manager requires bridge protocol v12. Install the matching full bot update.", true);
                    return;
                }

                page.SetBusy(false);
                page.SetSettings(result.inventory);
                page.SetResult(successMessage);
            }
            catch (Exception ex)
            {
                page.SetResult("Could not complete the request: " + ex.Message, true);
            }
            finally
            {
                inventoryRequests.Remove(profile);
                page.SetBusy(false);
            }
        }

        private async Task RefreshItems(string profile, Process process, int port, TabItem selected)
        {
            var page = itemsPages[profile];
            if (itemsRequests.Contains(profile)) return;
            itemsRevisions.TryGetValue(profile, out var revision);
            var reply = await new BridgeClient(port).GetItemsAsync(profile, process.Id);
            itemsRevisions.TryGetValue(profile, out var currentRevision);
            if (closing || currentPage != "items" || itemsRequests.Contains(profile) || revision != currentRevision || !ReferenceEquals(Tabs.SelectedItem, selected)) return;
            if (reply?.ok != true || reply.items == null || reply.status?.pid != process.Id ||
                !string.Equals(reply.status?.profile, profile, StringComparison.OrdinalIgnoreCase))
            {
                page.SetSettings(null);
                page.SetResult("Items bridge unavailable. Install the matching full bot update.", true);
                return;
            }
            if (reply.status.protocolVersion < BridgeClient.RequiredProtocolVersion)
            {
                page.SetSettings(null);
                page.SetResult("This Manager requires bridge protocol v12. Install the matching full bot update.", true);
                return;
            }
            page.SetSettings(reply.items);
        }

        private async void SetItemsOption(string profile, string name, bool value)
        {
            int pid = GetProcessId(profile);
            if (pid == 0) return;
            await ExecuteItemsRequest(profile,
                port => new BridgeClient(port).SetItemsAsync(profile, pid, name, value),
                "Items setting saved for " + profile + ".");
        }

        private async void SetItemsList(string profile, string name, string[] values)
        {
            int pid = GetProcessId(profile);
            if (pid == 0) return;
            await ExecuteItemsRequest(profile,
                port => new BridgeClient(port).SetItemsListAsync(profile, pid, name, values),
                "Item list saved for " + profile + ".");
        }

        private async void SetItemsShopping(string profile, ItemShoppingEntryInfo[] values)
        {
            int pid = GetProcessId(profile);
            if (pid == 0) return;
            await ExecuteItemsRequest(profile,
                port => new BridgeClient(port).SetItemsShoppingAsync(profile, pid, values),
                "Shopping list saved for " + profile + ".");
        }

        private async void LoadItemsProducts(string profile, int category, string search, bool showEquipment)
        {
            int pid = GetProcessId(profile);
            if (pid == 0) return;
            await ExecuteItemsRequest(profile,
                port => new BridgeClient(port).GetItemsProductsAsync(profile, pid, category, search, showEquipment),
                "Store products requested.");
        }

        private async void SearchItems(string profile, ItemsFilter filter)
        {
            int pid = GetProcessId(profile);
            if (pid == 0) return;
            await ExecuteItemsRequest(profile,
                port => new BridgeClient(port).SearchItemsAsync(profile, pid, filter),
                "Item catalog search requested.");
        }

        private async void SetItemsFilterAction(string profile, string action, string codeName, bool onlyChar)
        {
            int pid = GetProcessId(profile);
            if (pid == 0) return;
            await ExecuteItemsRequest(profile,
                port => new BridgeClient(port).ItemsActionAsync(profile, pid, action, codeName, onlyChar),
                action == "clearSearch" ? "Search results cleared." : "Item filter saved for " + profile + ".");
        }

        private async void RefreshItemsNow(string profile)
        {
            int pid = GetProcessId(profile);
            if (pid == 0) return;
            await ExecuteItemsRequest(profile,
                port => new BridgeClient(port).GetItemsAsync(profile, pid),
                "Items refreshed for " + profile + ".");
        }

        private async Task ExecuteItemsRequest(string profile, Func<int, Task<BridgeResponse>> request, string successMessage)
        {
            if (!itemsPages.TryGetValue(profile, out var page) || !processes.TryGetValue(profile, out var process))
                return;
            if (!itemsRequests.Add(profile)) return;
            itemsRevisions.TryGetValue(profile, out var revision);
            itemsRevisions[profile] = revision + 1;
            page.SetBusy(true);
            try
            {
                if (process.HasExited)
                {
                    page.SetSettings(null);
                    page.SetResult("Bot process exited.", true);
                    return;
                }
                int port = ProfileService.ReadBridgePort(botDir, profile, process.Id);
                if (port == 0)
                {
                    page.SetSettings(null);
                    page.SetResult("Bridge unavailable for " + profile + ".", true);
                    return;
                }
                var result = await request(port);
                if (result?.ok != true || result.items == null || result.status == null)
                {
                    page.MarkRequestFailed();
                    page.SetResult("Could not complete the request: " + (result?.error ?? "no response"), true);
                    return;
                }
                if (result.status.pid != process.Id ||
                    !string.Equals(result.status.profile, profile, StringComparison.OrdinalIgnoreCase))
                {
                    page.SetSettings(null);
                    page.SetResult("Response identity mismatch. The result is unknown; check the original bot window.", true);
                    return;
                }
                if (result.status.protocolVersion < BridgeClient.RequiredProtocolVersion)
                {
                    page.SetSettings(null);
                    page.SetResult("This Manager requires bridge protocol v12. Install the matching full bot update.", true);
                    return;
                }
                page.SetBusy(false);
                page.SetSettings(result.items);
                page.SetResult(successMessage);
            }
            catch (Exception ex)
            {
                page.MarkRequestFailed();
                page.SetResult("Could not complete the request: " + ex.Message, true);
            }
            finally
            {
                itemsRequests.Remove(profile);
                page.SetBusy(false);
            }
        }

        private async Task RefreshMap(string profile, Process process, int port, TabItem selected)
        {
            var page = mapPages[profile];
            if (mapRequests.Contains(profile)) return;
            mapRevisions.TryGetValue(profile, out var revision);
            var reply = await new BridgeClient(port).GetMapAsync(profile, process.Id);
            mapRevisions.TryGetValue(profile, out var currentRevision);
            if (closing || currentPage != "map" || mapRequests.Contains(profile) || revision != currentRevision || !ReferenceEquals(Tabs.SelectedItem, selected)) return;
            if (reply?.ok != true || reply.map == null || reply.status?.pid != process.Id ||
                !string.Equals(reply.status?.profile, profile, StringComparison.OrdinalIgnoreCase))
            {
                page.SetSettings(null);
                page.SetResult("Map bridge unavailable. Install the matching full bot update.", true);
                return;
            }
            if (reply.status.protocolVersion < BridgeClient.RequiredProtocolVersion)
            {
                page.SetSettings(null);
                page.SetResult("This Manager requires bridge protocol v12. Install the matching full bot update.", true);
                return;
            }
            page.SetSettings(reply.map);
            if (reply.map.playerReady)
                await RefreshMapImage(profile, process, port, selected);
        }

        private async Task RefreshMapImage(string profile, Process process, int port, TabItem selected)
        {
            if (!mapImageRequests.Add(profile)) return;
            mapRevisions.TryGetValue(profile, out var revision);
            try
            {
                var reply = await new BridgeClient(port).GetMapImageAsync(profile, process.Id);
                mapRevisions.TryGetValue(profile, out var currentRevision);
                if (closing || currentPage != "map" || revision != currentRevision || !ReferenceEquals(Tabs.SelectedItem, selected)) return;
                if (reply?.ok != true || reply.status?.pid != process.Id ||
                    !string.Equals(reply.status?.profile, profile, StringComparison.OrdinalIgnoreCase))
                    return;
                if (reply.status.protocolVersion < BridgeClient.RequiredProtocolVersion)
                    return;
                if (reply.map != null)
                    mapPages[profile].SetSettings(reply.map);
                mapPages[profile].SetMapImage(reply.mapImage, reply.mapFrameToken);
            }
            catch
            {
                // The last map frame remains visible; the next poll retries.
            }
            finally
            {
                mapImageRequests.Remove(profile);
            }
        }

        private async void SetMapOption(string profile, string name, bool value)
        {
            int pid = GetProcessId(profile);
            if (pid == 0) return;
            await ExecuteMapRequest(profile,
                port => new BridgeClient(port).SetMapAsync(profile, pid, name, value),
                name == "collisionDetection" ? "Collision detection updated for this bot process." : "Auto-select-unique saved for " + profile + ".");
        }

        private async void SetMapView(string profile, int viewType)
        {
            int pid = GetProcessId(profile);
            if (pid == 0) return;
            await ExecuteMapRequest(profile,
                port => new BridgeClient(port).SetMapViewAsync(profile, pid, viewType),
                "Map filter updated.");
        }

        private async void SetMapAction(string profile, string action, float x, float y, string frameToken)
        {
            int pid = GetProcessId(profile);
            if (pid == 0) return;
            string success = action switch
            {
                "moveTo" => "Map movement request sent to " + profile + ".",
                "resetNavMesh" => "NavMesh view reset to the player.",
                _ => "Map refreshed for " + profile + "."
            };
            await ExecuteMapRequest(profile,
                port => new BridgeClient(port).MapActionAsync(profile, pid, action, x, y, frameToken),
                success);
        }

        private async Task ExecuteMapRequest(string profile, Func<int, Task<BridgeResponse>> request, string successMessage)
        {
            if (!mapPages.TryGetValue(profile, out var page) || !processes.TryGetValue(profile, out var process))
                return;
            if (!mapRequests.Add(profile)) return;
            mapRevisions.TryGetValue(profile, out var revision);
            mapRevisions[profile] = revision + 1;
            page.SetBusy(true);
            try
            {
                if (process.HasExited)
                {
                    page.SetSettings(null);
                    page.SetResult("Bot process exited.", true);
                    return;
                }
                int port = ProfileService.ReadBridgePort(botDir, profile, process.Id);
                if (port == 0)
                {
                    page.SetSettings(null);
                    page.SetResult("Bridge unavailable for " + profile + ".", true);
                    return;
                }
                var result = await request(port);
                if (result?.ok != true || result.map == null || result.status == null)
                {
                    page.SetResult("Could not complete the request: " + (result?.error ?? "no response"), true);
                    return;
                }
                if (result.status.pid != process.Id ||
                    !string.Equals(result.status.profile, profile, StringComparison.OrdinalIgnoreCase))
                {
                    page.SetSettings(null);
                    page.SetResult("Response identity mismatch. The result is unknown; check the original bot window.", true);
                    return;
                }
                if (result.status.protocolVersion < BridgeClient.RequiredProtocolVersion)
                {
                    page.SetSettings(null);
                    page.SetResult("This Manager requires bridge protocol v12. Install the matching full bot update.", true);
                    return;
                }
                page.SetBusy(false);
                page.SetSettings(result.map);
                page.SetResult(successMessage);
            }
            catch (Exception ex)
            {
                page.SetResult("Could not complete the request: " + ex.Message, true);
            }
            finally
            {
                mapRequests.Remove(profile);
                page.SetBusy(false);
            }
        }

        private async Task RefreshStatistics(string profile, Process process, int port, TabItem selected)
        {
            var page = statisticsPages[profile];
            if (statisticsRequests.Contains(profile)) return;
            statisticsRevisions.TryGetValue(profile, out var revision);
            var reply = await new BridgeClient(port).GetStatisticsAsync(profile, process.Id);
            statisticsRevisions.TryGetValue(profile, out var currentRevision);
            if (closing || currentPage != "statistics" || statisticsRequests.Contains(profile) || revision != currentRevision || !ReferenceEquals(Tabs.SelectedItem, selected)) return;
            if (reply?.ok != true || reply.statistics == null || reply.status?.pid != process.Id ||
                !string.Equals(reply.status?.profile, profile, StringComparison.OrdinalIgnoreCase))
            {
                page.SetSettings(null);
                page.SetResult("Statistics bridge unavailable. Install the matching full bot update.", true);
                return;
            }
            if (reply.status.protocolVersion < BridgeClient.RequiredProtocolVersion)
            {
                page.SetSettings(null);
                page.SetResult("This Manager requires bridge protocol v12. Install the matching full bot update.", true);
                return;
            }
            page.SetSettings(reply.statistics);
        }

        private async void RefreshStatisticsNow(string profile)
        {
            int pid = GetProcessId(profile);
            if (pid == 0) return;
            await ExecuteStatisticsRequest(profile,
                port => new BridgeClient(port).GetStatisticsAsync(profile, pid),
                "Statistics refreshed for " + profile + ".");
        }

        private async void SetStatisticsOption(string profile, string name, bool value)
        {
            int pid = GetProcessId(profile);
            if (pid == 0) return;
            await ExecuteStatisticsRequest(profile,
                port => new BridgeClient(port).SetStatisticsAsync(profile, pid, name, value),
                "Statistics filters saved for " + profile + ".");
        }

        private async void SetStatisticsAction(string profile, string action, string statisticName)
        {
            int pid = GetProcessId(profile);
            if (pid == 0) return;
            string success = action switch
            {
                "resetAll" => "All statistics reset for " + profile + ".",
                "resetStatistic" => "Selected statistic reset for " + profile + ".",
                _ => "Statistics refreshed for " + profile + "."
            };
            await ExecuteStatisticsRequest(profile,
                port => new BridgeClient(port).StatisticsActionAsync(profile, pid, action, statisticName),
                success);
        }

        private async Task ExecuteStatisticsRequest(string profile, Func<int, Task<BridgeResponse>> request, string successMessage)
        {
            if (!statisticsPages.TryGetValue(profile, out var page) || !processes.TryGetValue(profile, out var process))
                return;
            if (!statisticsRequests.Add(profile)) return;
            statisticsRevisions.TryGetValue(profile, out var revision);
            statisticsRevisions[profile] = revision + 1;
            page.SetBusy(true);
            try
            {
                if (process.HasExited)
                {
                    page.SetSettings(null);
                    page.SetResult("Bot process exited.", true);
                    return;
                }
                int port = ProfileService.ReadBridgePort(botDir, profile, process.Id);
                if (port == 0)
                {
                    page.SetSettings(null);
                    page.SetResult("Bridge unavailable for " + profile + ".", true);
                    return;
                }
                var result = await request(port);
                if (result?.ok != true || result.statistics == null || result.status == null)
                {
                    page.SetResult("Could not complete the request: " + (result?.error ?? "no response"), true);
                    return;
                }
                if (result.status.pid != process.Id ||
                    !string.Equals(result.status.profile, profile, StringComparison.OrdinalIgnoreCase))
                {
                    page.SetSettings(null);
                    page.SetResult("Response identity mismatch. The result is unknown; check the original bot window.", true);
                    return;
                }
                if (result.status.protocolVersion < BridgeClient.RequiredProtocolVersion)
                {
                    page.SetSettings(null);
                    page.SetResult("This Manager requires bridge protocol v12. Install the matching full bot update.", true);
                    return;
                }
                page.SetBusy(false);
                page.SetSettings(result.statistics);
                page.SetResult(successMessage);
            }
            catch (Exception ex)
            {
                page.SetResult("Could not complete the request: " + ex.Message, true);
            }
            finally
            {
                statisticsRequests.Remove(profile);
                page.SetBusy(false);
            }
        }

        private async Task RefreshLog(string profile, Process process, int port, TabItem selected)
        {
            var page = logPages[profile];
            if (logRequests.Contains(profile)) return;
            logRevisions.TryGetValue(profile, out var revision);
            var reply = await new BridgeClient(port).GetLogAsync(profile, process.Id);
            logRevisions.TryGetValue(profile, out var currentRevision);
            if (closing || currentPage != "log" || logRequests.Contains(profile) || revision != currentRevision || !ReferenceEquals(Tabs.SelectedItem, selected)) return;
            if (reply?.ok != true || reply.log == null || reply.status?.pid != process.Id ||
                !string.Equals(reply.status?.profile, profile, StringComparison.OrdinalIgnoreCase))
            {
                page.SetSettings(null);
                page.SetResult("Log bridge unavailable. Install the matching full bot update.", true);
                return;
            }
            if (reply.status.protocolVersion < BridgeClient.RequiredProtocolVersion)
            {
                page.SetSettings(null);
                page.SetResult("This Manager requires bridge protocol v12. Install the matching full bot update.", true);
                return;
            }
            page.SetSettings(reply.log);
        }

        private async void RefreshLogNow(string profile)
        {
            int pid = GetProcessId(profile);
            if (pid == 0) return;
            await ExecuteLogRequest(profile, port => new BridgeClient(port).GetLogAsync(profile, pid), "Log refreshed for " + profile + ".");
        }

        private async void SetLogOption(string profile, string name, bool value)
        {
            int pid = GetProcessId(profile);
            if (pid == 0) return;
            await ExecuteLogRequest(profile, port => new BridgeClient(port).SetLogAsync(profile, pid, name, value),
                name == "enabled" ? (value ? "Original logging enabled for " + profile + "." : "Original logging paused for " + profile + ".") : "Log display filter updated.");
        }

        private async void SetLogAction(string profile, string action)
        {
            int pid = GetProcessId(profile);
            if (pid == 0) return;
            await ExecuteLogRequest(profile, port => new BridgeClient(port).LogActionAsync(profile, pid, action),
                action == "clear" ? "Log history cleared for " + profile + ". Daily files were kept." : "Log refreshed for " + profile + ".");
        }

        private async Task ExecuteLogRequest(string profile, Func<int, Task<BridgeResponse>> request, string successMessage)
        {
            if (!logPages.TryGetValue(profile, out var page) || !processes.TryGetValue(profile, out var process)) return;
            if (!logRequests.Add(profile)) return;
            logRevisions.TryGetValue(profile, out var revision);
            logRevisions[profile] = revision + 1;
            page.SetBusy(true);
            try
            {
                if (process.HasExited) { page.SetSettings(null); page.SetResult("Bot process exited.", true); return; }
                int port = ProfileService.ReadBridgePort(botDir, profile, process.Id);
                if (port == 0) { page.SetSettings(null); page.SetResult("Bridge unavailable for " + profile + ".", true); return; }
                var result = await request(port);
                if (result?.ok != true || result.log == null || result.status == null)
                {
                    page.SetResult("Could not complete the request: " + (result?.error ?? "no response"), true);
                    return;
                }
                if (result.status.pid != process.Id || !string.Equals(result.status.profile, profile, StringComparison.OrdinalIgnoreCase))
                {
                    page.SetSettings(null);
                    page.SetResult("Response identity mismatch. Check the original bot window.", true);
                    return;
                }
                if (result.status.protocolVersion < BridgeClient.RequiredProtocolVersion)
                {
                    page.SetSettings(null);
                    page.SetResult("This Manager requires bridge protocol v12. Install the matching full bot update.", true);
                    return;
                }
                page.SetBusy(false);
                page.SetSettings(result.log);
                page.SetResult(successMessage);
            }
            catch (Exception ex) { page.SetResult("Could not complete the request: " + ex.Message, true); }
            finally { logRequests.Remove(profile); page.SetBusy(false); }
        }

        private async Task RefreshChat(string profile, Process process, int port, TabItem selected)
        {
            var page = chatPages[profile];
            if (chatRequests.Contains(profile)) return;
            chatRevisions.TryGetValue(profile, out var revision);
            var reply = await new BridgeClient(port).GetChatAsync(profile, process.Id);
            chatRevisions.TryGetValue(profile, out var currentRevision);
            if (closing || currentPage != "chat" || chatRequests.Contains(profile) || revision != currentRevision || !ReferenceEquals(Tabs.SelectedItem, selected)) return;
            if (reply?.ok != true || reply.chat == null || reply.status?.pid != process.Id ||
                !string.Equals(reply.status?.profile, profile, StringComparison.OrdinalIgnoreCase))
            {
                page.SetSettings(null);
                page.SetResult("Chat bridge unavailable. Install the matching full bot update.", true);
                return;
            }
            if (reply.status.protocolVersion < BridgeClient.RequiredProtocolVersion)
            {
                page.SetSettings(null);
                page.SetResult("This Manager requires bridge protocol v12. Install the matching full bot update.", true);
                return;
            }
            page.SetSettings(reply.chat);
        }

        private async void RefreshChatNow(string profile)
        {
            int pid = GetProcessId(profile);
            if (pid == 0) return;
            await ExecuteChatRequest(profile,
                port => new BridgeClient(port).GetChatAsync(profile, pid),
                "Chat refreshed for " + profile + ".");
        }

        private async void SendChatMessage(string profile, string channel, string message, string receiver)
        {
            int pid = GetProcessId(profile);
            if (pid == 0) return;
            await ExecuteChatRequest(profile,
                port => new BridgeClient(port).SendChatAsync(profile, pid, channel, message, receiver),
                "Chat request sent to " + profile + ".", true);
        }

        private async void SetChatAction(string profile, string action, string channel)
        {
            int pid = GetProcessId(profile);
            if (pid == 0) return;
            string success = action switch
            {
                "clearAll" => "All chat conversations cleared for " + profile + ".",
                "clear" => "Chat conversation cleared for " + profile + ".",
                _ => "Chat refreshed for " + profile + "."
            };
            await ExecuteChatRequest(profile,
                port => new BridgeClient(port).ChatActionAsync(profile, pid, action, channel),
                success);
        }

        private async Task ExecuteChatRequest(string profile, Func<int, Task<BridgeResponse>> request, string successMessage, bool clearMessageOnSuccess = false)
        {
            if (!chatPages.TryGetValue(profile, out var page) || !processes.TryGetValue(profile, out var process))
                return;
            if (!chatRequests.Add(profile)) return;
            chatRevisions.TryGetValue(profile, out var revision);
            chatRevisions[profile] = revision + 1;
            page.SetBusy(true);
            try
            {
                if (process.HasExited)
                {
                    page.SetSettings(null);
                    page.SetResult("Bot process exited.", true);
                    return;
                }
                int port = ProfileService.ReadBridgePort(botDir, profile, process.Id);
                if (port == 0)
                {
                    page.SetSettings(null);
                    page.SetResult("Bridge unavailable for " + profile + ".", true);
                    return;
                }
                var result = await request(port);
                if (result?.ok != true || result.chat == null || result.status == null)
                {
                    page.SetResult((clearMessageOnSuccess ? "Send result may be unknown; check the conversation before retrying. " : "Could not complete the request: ") + (result?.error ?? "no response"), true);
                    return;
                }
                if (result.status.pid != process.Id ||
                    !string.Equals(result.status.profile, profile, StringComparison.OrdinalIgnoreCase))
                {
                    page.SetSettings(null);
                    page.SetResult("Response identity mismatch. The result is unknown; check the original bot window.", true);
                    return;
                }
                if (result.status.protocolVersion < BridgeClient.RequiredProtocolVersion)
                {
                    page.SetSettings(null);
                    page.SetResult("This Manager requires bridge protocol v12. Install the matching full bot update.", true);
                    return;
                }
                page.SetBusy(false);
                page.SetSettings(result.chat);
                if (clearMessageOnSuccess)
                    page.MarkMessageSent();
                page.SetResult(successMessage);
            }
            catch (Exception ex)
            {
                page.SetResult((clearMessageOnSuccess ? "Send result may be unknown; check the conversation before retrying. " : "Could not complete the request: ") + ex.Message, true);
            }
            finally
            {
                chatRequests.Remove(profile);
                page.SetBusy(false);
            }
        }

        private async void SendBotCommand(string profile, bool start)
        {
            if (!dashboards.TryGetValue(profile, out var dashboard) || !processes.TryGetValue(profile, out var process)) return;
            dashboard.SetBusy(true);
            try
            {
                if (process.HasExited) { dashboard.SetResult("Bot process has exited."); return; }
                var port = ProfileService.ReadBridgePort(botDir, profile, process.Id);
                if (port == 0) { dashboard.SetResult("Bridge is not available."); return; }
                var bridge = new BridgeClient(port);
                var check = await bridge.GetStatusAsync();
                var status = check?.status;
                if (check?.ok != true || status == null || status.pid != process.Id ||
                    !string.Equals(status.profile, profile, StringComparison.OrdinalIgnoreCase))
                { dashboard.SetResult("Bridge identity mismatch. Command not sent."); return; }
                if (start && (!status.online || !status.ready || string.IsNullOrWhiteSpace(status.botbase)))
                { dashboard.SetResult("Connect a character and select a botbase before starting."); return; }
                if (start == status.botRunning)
                { dashboard.SetResult(start ? "Bot is already running." : "Bot is already stopped."); return; }
                var result = start ? await bridge.StartBotAsync() : await bridge.StopBotAsync();
                if (result?.ok != true) { dashboard.SetResult("Command failed: " + (result?.error ?? "no response")); return; }
                if (result.status?.pid != process.Id || !string.Equals(result.status?.profile, profile, StringComparison.OrdinalIgnoreCase))
                { dashboard.SetResult("Response identity mismatch; check the original bot window."); return; }
                dashboard.SetStatus(result.status, result.status.online ? "Online" : "Offline");
                dashboard.SetResult(result.status.botRunning == start ? (start ? "Bot started." : "Bot stopped.") : "Command returned, but the bot did not change state. Check the original bot window.");
            }
            catch (Exception ex) { dashboard.SetResult("Command failed: " + ex.Message); }
            finally { dashboard.SetBusy(false); }
        }

        [DllImport("user32.dll")] static extern bool EnumWindows(EnumWindowsProc callback, IntPtr param);
        [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr hwnd, out uint pid);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassName(IntPtr hwnd, System.Text.StringBuilder name, int max);
        [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr hwnd);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr GetProp(IntPtr hwnd, string name);
        delegate bool EnumWindowsProc(IntPtr hwnd, IntPtr param);
        private static IntPtr FindMainWindow(int pid)
        {
            IntPtr result = IntPtr.Zero;
            EnumWindows((hwnd, param) => {
                GetWindowThreadProcessId(hwnd, out var owner);
                if (owner == (uint)pid && IsWindowVisible(hwnd) && GetProp(hwnd, "OasisBotManagerMainWindow") != IntPtr.Zero) { result = hwnd; return false; }
                return true;
            }, IntPtr.Zero);
            return result;
        }
        private void Window_Closing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            closing = true;
            statusTimer.Stop();
            DetachInput();
            // Restore windows before the hosting controls are destroyed. Bots keep running independently.
            foreach (var entry in originalStyles) { SetParent(entry.Key, IntPtr.Zero); SetWindowLong(entry.Key, -16, entry.Value); ShowWindow(entry.Key, 5); }
        }
    }
}
