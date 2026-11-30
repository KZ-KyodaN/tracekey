using System.Diagnostics;
using System.Windows;
using TraceKey.App.Services;
using TraceKey.Platform;

namespace TraceKey.App.Views;

public partial class GeneralView : System.Windows.Controls.UserControl
{
    private readonly AppCoordinator _coordinator;
    private bool _loading;

    public GeneralView(AppCoordinator coordinator)
    {
        InitializeComponent();
        _coordinator = coordinator;
        Refresh();
    }

    public void Refresh()
    {
        _loading = true;
        try
        {
            var s = _coordinator.Settings;
            StartupCheck.IsChecked = StartupManager.IsStartupEnabled();
            TrayCheck.IsChecked = s.MinimizeToTray;
            StartMinimizedCheck.IsChecked = s.StartMinimized;
        }
        finally
        {
            _loading = false;
        }
    }

    private void StartupCheck_Changed(object sender, RoutedEventArgs e)
    {
        if (_loading) return;
        string exe = Process.GetCurrentProcess().MainModule?.FileName ?? string.Empty;
        bool enabled = StartupCheck.IsChecked == true;
        if (!string.IsNullOrEmpty(exe))
            StartupManager.SetStartupEnabled(enabled, exe);

        _coordinator.Settings.LaunchAtStartup = enabled;
        _coordinator.SettingsManager.Save();
    }

    private void GeneralCheck_Changed(object sender, RoutedEventArgs e)
    {
        if (_loading) return;
        _coordinator.Settings.MinimizeToTray = TrayCheck.IsChecked == true;
        _coordinator.Settings.StartMinimized = StartMinimizedCheck.IsChecked == true;
        _coordinator.SettingsManager.Save();
    }

    private void ResetPosition_Click(object sender, RoutedEventArgs e)
    {
        _coordinator.Settings.OverlayLeft = -1;
        _coordinator.Settings.OverlayTop = -1;
        _coordinator.SettingsManager.Save();
        _coordinator.Overlay.PositionOverlay();
    }

    private void ResetSettings_Click(object sender, RoutedEventArgs e)
    {
        _coordinator.SettingsManager.ResetToDefaults();
        _coordinator.ApplyAllSettings();
        _coordinator.Overlay.PositionOverlay();
        Refresh();
    }
}
