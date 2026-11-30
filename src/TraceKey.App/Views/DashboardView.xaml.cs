using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using TraceKey.App.Services;
using TraceKey.Core.Models;
using TraceKey.Platform;

namespace TraceKey.App.Views;

public partial class DashboardView : System.Windows.Controls.UserControl
{
    private readonly AppCoordinator _coordinator;
    private bool _isRefreshing;

    public DashboardView(AppCoordinator coordinator)
    {
        InitializeComponent();
        _coordinator = coordinator;
        _coordinator.StateChanged += () => Dispatcher.BeginInvoke(Refresh);
        Refresh();
    }

    public void Refresh()
    {
        _isRefreshing = true;
        try
        {
            var s = _coordinator.Settings;
            bool enabled = s.OverlayEnabled;

            StatusText.Text = enabled ? "Active" : "Paused";
            StatusDot.Fill = (System.Windows.Media.Brush)FindResource(enabled ? "SuccessBrush" : "WarningBrush");
            ToggleOverlayBtn.Content = enabled ? "Disable Overlay" : "Enable Overlay";

            ModeValueText.Text = s.ActivationMode switch
            {
                ActivationMode.KeyboardHold => "Keyboard Hold",
                ActivationMode.MouseHold => "Mouse / Pen Hold",
                ActivationMode.Hybrid => "Hybrid",
                _ => "Keyboard Hold"
            };
            KeyValueText.Text = $"Key: {VirtualKeyHelper.GetDisplayName(s.ActivationVirtualKey)}";

            LayoutSelector.ItemsSource = _coordinator.LayoutManager.Layouts.ToList();
            LayoutSelector.SelectedValue = s.ActiveLayoutId;
            LayoutLangText.Text = $"Language: {_coordinator.ActiveLayout.LanguageCode.ToUpperInvariant()}";

            AlgoValueText.Text = s.Algorithm.ToString();
            AutoCorrectText.Text = $"Auto-correct: {(s.EnableAutoCorrect ? "Enabled" : "Disabled")}";

            RecentWordsList.ItemsSource = _coordinator.Dictionary.GetHistory(15)
                .Select(h => $"{h.Word}  [{h.LanguageCode.ToUpperInvariant()}]  <-  {h.RawSequence}")
                .ToList();
        }
        finally
        {
            _isRefreshing = false;
        }
    }

    private void ToggleOverlayBtn_Click(object sender, RoutedEventArgs e)
    {
        _coordinator.Settings.OverlayEnabled = !_coordinator.Settings.OverlayEnabled;
        _coordinator.SettingsManager.Save();
        _coordinator.ApplyAllSettings();
        Refresh();
    }

    private void PreviewOverlayBtn_Click(object sender, RoutedEventArgs e)
    {
        _coordinator.SetEditMode(!_coordinator.Overlay.IsEditMode);
        Refresh();
    }

    private void LayoutSelector_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_isRefreshing || LayoutSelector.SelectedValue is not string id) return;
        _coordinator.Settings.ActiveLayoutId = id;
        _coordinator.SettingsManager.Save();
        _coordinator.ApplyAllSettings();
        Refresh();
    }
}
