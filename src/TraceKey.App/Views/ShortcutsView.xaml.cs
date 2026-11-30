using System.Windows;
using System.Windows.Controls;
using TraceKey.App.Services;
using TraceKey.Core.Models;
using TraceKey.Platform;

namespace TraceKey.App.Views;

public partial class ShortcutsView : System.Windows.Controls.UserControl
{
    private readonly AppCoordinator _coordinator;
    private bool _loading;

    public ShortcutsView(AppCoordinator coordinator)
    {
        InitializeComponent();
        _coordinator = coordinator;

        ActivationKeyCombo.ItemsSource = VirtualKeyHelper.SupportedActivationKeys;
        ActivationKeyCombo.DisplayMemberPath = "DisplayName";
        ActivationKeyCombo.SelectedValuePath = "VirtualKey";

        CancelKeyCombo.ItemsSource = VirtualKeyHelper.SupportedCancelKeys;
        CancelKeyCombo.DisplayMemberPath = "DisplayName";
        CancelKeyCombo.SelectedValuePath = "VirtualKey";

        Refresh();
    }

    public void Refresh()
    {
        _loading = true;
        try
        {
            var s = _coordinator.Settings;
            ModeKeyboardRadio.IsChecked = s.ActivationMode == ActivationMode.KeyboardHold;
            ModeMouseRadio.IsChecked = s.ActivationMode == ActivationMode.MouseHold;
            ModeHybridRadio.IsChecked = s.ActivationMode == ActivationMode.Hybrid;
            ShowOnlyWhenActiveCheck.IsChecked = s.ShowOverlayOnlyWhenActive;
            ActivationKeyCombo.SelectedValue = s.ActivationVirtualKey;
            CancelKeyCombo.SelectedValue = s.EmergencyCancelVirtualKey;
        }
        finally
        {
            _loading = false;
        }
    }

    private void Save()
    {
        if (_loading) return;
        var s = _coordinator.Settings;
        if (ModeKeyboardRadio.IsChecked == true) s.ActivationMode = ActivationMode.KeyboardHold;
        else if (ModeMouseRadio.IsChecked == true) s.ActivationMode = ActivationMode.MouseHold;
        else if (ModeHybridRadio.IsChecked == true) s.ActivationMode = ActivationMode.Hybrid;

        s.ShowOverlayOnlyWhenActive = ShowOnlyWhenActiveCheck.IsChecked == true;
        if (ActivationKeyCombo.SelectedValue is int actVk) s.ActivationVirtualKey = actVk;
        if (CancelKeyCombo.SelectedValue is int cancelVk) s.EmergencyCancelVirtualKey = cancelVk;

        _coordinator.SettingsManager.Save();
        _coordinator.ApplyAllSettings();
    }

    private void ModeRadio_Checked(object sender, RoutedEventArgs e) => Save();
    private void AnyCheck_Changed(object sender, RoutedEventArgs e) => Save();
    private void KeyCombo_SelectionChanged(object sender, SelectionChangedEventArgs e) => Save();
}
