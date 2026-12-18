using System;
using System.ComponentModel;
using System.IO;
using System.Windows.Forms;
using RSBot.Core;
using RSBot.Core.Event;
using SDUI.Controls;

namespace RSBot.Log.Views;

[ToolboxItem(false)]
public partial class Main : DoubleBufferedControl
{
    private bool _loadingSettings;

    /// <summary>
    ///     Initializes a new instance of the <see cref="Main" /> class.
    /// </summary>
    public Main()
    {
        InitializeComponent();
        LoadConfig();
        EventManager.SubscribeEvent("OnAddLog", new Action<string, LogLevel>(AppendLog));
        RSBot.Core.Bridge.LogBridge.RefreshView = RefreshFromBridge;

        if (!Kernel.Debug)
        {
            checkDebug.Checked = false;
            checkError.Visible = false;
            checkNormal.Visible = false;
            checkWarning.Visible = false;
            checkDebug.Visible = false;
        }
        UpdateBridgeFilters();
    }

    /// <summary>
    ///     Appends the log.
    /// </summary>
    /// <param name="message">The message.</param>
    public void AppendLog(string message, LogLevel level = LogLevel.Notify)
    {
        if (IsDisposed || Disposing)
            return;

        if (this.InvokeRequired)
        {
            try
            {
                BeginInvoke(new Action<string, LogLevel>(AppendLog), message, level);
            }
            catch (InvalidOperationException) when (IsDisposed || Disposing || !IsHandleCreated) { }
            return;
        }

        if (!checkEnabled.Checked)
            return;

        var logFile = Path.Combine(
            Kernel.BasePath,
            "User",
            "Logs",
            Game.Player == null
                ? "Environment"
                : $"{RSBot.Core.Components.ProfileManager.SelectedProfile}-{Game.Player.Name}",
            $"{DateTime.Now:dd-MM-yyyy}.txt"
        );

        if (level == LogLevel.Debug && !checkDebug.Checked)
            return;

        if (level == LogLevel.Error && !checkError.Checked)
            return;

        if (level == LogLevel.Notify && !checkNormal.Checked)
            return;

        if (level == LogLevel.Warning && !checkWarning.Checked)
            return;

        txtLog.Write($"<{level}> \t{message}", true, Kernel.Debug, logFile);
    }

    /// <summary>
    ///     Loads the configuration.
    /// </summary>
    private void LoadConfig()
    {
        _loadingSettings = true;
        try { checkEnabled.Checked = GlobalConfig.Profile.Bot.EnableLog; }
        finally { _loadingSettings = false; }
    }

    /// <summary>
    ///     Handles the CheckedChanged event of the checkEnabled control.
    /// </summary>
    /// <param name="sender">The source of the event.</param>
    /// <param name="e">The <see cref="EventArgs" /> instance containing the event data.</param>
    private void checkEnabled_CheckedChanged(object sender, EventArgs e)
    {
        if (_loadingSettings) return;
        GlobalConfig.Profile.Bot.EnableLog = checkEnabled.Checked;
        GlobalConfig.Save();
        UpdateBridgeFilters();
    }

    private void checkFilter_CheckedChanged(object sender, EventArgs e)
    {
        if (_loadingSettings) return;
        UpdateBridgeFilters();
    }

    private void UpdateBridgeFilters()
    {
        LogBridgeIntegration.SetFiltersFromView(checkEnabled.Checked, checkNormal.Checked,
            checkDebug.Checked, checkWarning.Checked, checkError.Checked);
    }

    public void RefreshFromBridge()
    {
        if (IsDisposed || Disposing) return;
        var filters = LogBridgeIntegration.GetFilters();
        _loadingSettings = true;
        try
        {
            checkEnabled.Checked = filters.Enabled;
            checkNormal.Checked = filters.Normal;
            checkDebug.Checked = filters.Debug && Kernel.Debug;
            checkWarning.Checked = filters.Warning;
            checkError.Checked = filters.Error;
        }
        finally { _loadingSettings = false; }
    }

    public void ClearFromBridge()
    {
        if (!IsDisposed && !Disposing) txtLog.Text = string.Empty;
    }

    /// <summary>
    ///     Handles the Click event of the btnReset control.
    /// </summary>
    /// <param name="sender">The source of the event.</param>
    /// <param name="e">The <see cref="EventArgs" /> instance containing the event data.</param>
    private void btnReset_Click(object sender, EventArgs e)
    {
        LogBridgeIntegration.ClearFromOriginal();
    }
}
