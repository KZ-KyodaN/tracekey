using System.Windows;
using System.Windows.Controls;
using TraceKey.App.Services;
using TraceKey.Core.Models;

namespace TraceKey.App.Views;

public partial class AppearanceView : System.Windows.Controls.UserControl
{
    private readonly AppCoordinator _coordinator;
    private bool _loading;

    public AppearanceView(AppCoordinator coordinator)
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
            ThemeCombo.SelectedIndex = (int)s.ThemeMode;
            OpacitySlider.Value = s.OverlayOpacity;
            OpacityText.Text = $"{(int)(s.OverlayOpacity * 100)}%";
            ShapeCombo.SelectedIndex = (int)s.KeyShape;
            BorderSlider.Value = s.KeyBorderThickness;
            BorderText.Text = $"{s.KeyBorderThickness:0.0}px";
            KeyBgBox.Text = s.KeyBackgroundColor;
            KeyTextBox.Text = s.KeyTextColor;
            KeyHighlightBox.Text = s.KeyHighlightColor;
            TrailColorBox.Text = s.TrailColor;
            TrailThickSlider.Value = s.TrailThickness;
            TrailThickText.Text = $"{s.TrailThickness:0.0}px";
            EffectsCheck.IsChecked = s.EnableVisualEffects;
            PillCheck.IsChecked = s.ShowRecognizedLettersPill;
        }
        finally
        {
            _loading = false;
        }
    }

    private void SaveAndApply()
    {
        if (_loading || !IsLoaded || _coordinator is null) return;
        var s = _coordinator.Settings;
        s.ThemeMode = (ThemeMode)Math.Max(0, ThemeCombo.SelectedIndex);
        s.OverlayOpacity = Math.Round(OpacitySlider.Value, 2);
        OpacityText.Text = $"{(int)(s.OverlayOpacity * 100)}%";
        s.KeyShape = (KeyShape)Math.Max(0, ShapeCombo.SelectedIndex);
        s.KeyBorderThickness = Math.Round(BorderSlider.Value, 1);
        BorderText.Text = $"{s.KeyBorderThickness:0.0}px";
        s.KeyBackgroundColor = KeyBgBox.Text.Trim();
        s.KeyTextColor = KeyTextBox.Text.Trim();
        s.KeyHighlightColor = KeyHighlightBox.Text.Trim();
        s.TrailColor = TrailColorBox.Text.Trim();
        s.TrailThickness = Math.Round(TrailThickSlider.Value, 1);
        TrailThickText.Text = $"{s.TrailThickness:0.0}px";
        s.EnableVisualEffects = EffectsCheck.IsChecked == true;
        s.ShowRecognizedLettersPill = PillCheck.IsChecked == true;

        _coordinator.SettingsManager.Save();
        _coordinator.ApplyAllSettings();
    }

    private void AnyControl_Changed(object sender, SelectionChangedEventArgs e) => SaveAndApply();
    private void AnySlider_Changed(object sender, RoutedPropertyChangedEventArgs<double> e) => SaveAndApply();
    private void AnyText_Changed(object sender, TextChangedEventArgs e) => SaveAndApply();
    private void AnyCheck_Changed(object sender, RoutedEventArgs e) => SaveAndApply();
}
